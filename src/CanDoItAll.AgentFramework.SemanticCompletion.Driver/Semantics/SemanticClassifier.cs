using System.Collections.Frozen;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticClassifier<TLabel> : ISemanticClassifier<TLabel>
    where TLabel : struct, Enum
{
    private readonly CompiledSemanticIntentCatalog<TLabel> _catalog;
    private readonly ISemanticTextRanker _ranker;
    private readonly FrozenDictionary<string, CompiledSemanticIntentPhrase<TLabel>> _phrasesByCandidateKey;
    private readonly ISemanticGuardDetector<TLabel>? _guardDetector;
    private readonly int _maxMatches;

    private SemanticClassifier(
        CompiledSemanticIntentCatalog<TLabel> catalog,
        ISemanticTextRanker ranker,
        ISemanticGuardDetector<TLabel>? guardDetector,
        int maxMatches)
    {
        _catalog = catalog;
        _ranker = ranker;
        _phrasesByCandidateKey = catalog.Phrases.ToFrozenDictionary(
            static phrase => phrase.CandidateKey,
            StringComparer.Ordinal);
        _guardDetector = guardDetector;
        _maxMatches = maxMatches;
    }

    public static async ValueTask<SemanticClassifier<TLabel>> CreateAsync(
        SemanticIntentRegistry<TLabel> registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        ISemanticGuardDetector<TLabel>? guardDetector = null,
        SemanticClassifierOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(embeddingGenerator);

        var maxMatches = options?.MaxMatches ?? new SemanticClassifierOptions().MaxMatches;
        if (maxMatches <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                maxMatches,
                "MaxMatches must be greater than zero.");
        }

        // Compile before the first await so callers cannot mutate registry DTOs while
        // candidate embeddings are being initialized.
        var catalog = CompiledSemanticIntentCatalog<TLabel>.Compile(registry);
        var candidates = catalog.Phrases.Select(static phrase => new SemanticTextCandidate(
            phrase.CandidateKey,
            phrase.Phrase));
        var ranker = await SemanticTextRanker.CreateAsync(
            candidates,
            embeddingGenerator,
            cancellationToken).ConfigureAwait(false);

        return new SemanticClassifier<TLabel>(
            catalog,
            ranker,
            guardDetector,
            maxMatches);
    }

    public async ValueTask<SemanticClassificationResult<TLabel>> ClassifyAsync(
        SemanticClassificationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedText = TextNormalizer.Normalize(request.Text);
        if (string.IsNullOrEmpty(normalizedText))
        {
            return SemanticClassificationResult<TLabel>.Unknown(guardHits: ["empty_text"]);
        }

        var guardHit = _guardDetector?.DetectDecisiveGuard(normalizedText);
        if (guardHit is not null)
        {
            if (!guardHit.Label.HasValue)
            {
                return SemanticClassificationResult<TLabel>.Unknown(
                    guardHits: [$"{guardHit.Category}:{guardHit.Phrase}"]);
            }

            return new SemanticClassificationResult<TLabel>(
                guardHit.Label.Value,
                SemanticClassificationDecision.Accepted,
                1,
                1,
                $"guard:{guardHit.Category}",
                guardHit.Phrase,
                Array.Empty<SemanticClassificationMatch<TLabel>>(),
                [$"{guardHit.Category}:{guardHit.Phrase}"]);
        }

        var rankedMatches = await _ranker
            .RankAsync(request.Text, _maxMatches, cancellationToken)
            .ConfigureAwait(false);
        if (rankedMatches.Count == 0)
        {
            return SemanticClassificationResult<TLabel>.Unknown();
        }

        var matches = rankedMatches
            .Select(match =>
            {
                var phrase = _phrasesByCandidateKey[match.Key];
                return new SemanticClassificationMatch<TLabel>(
                    phrase.Label,
                    phrase.IntentKey,
                    phrase.Phrase,
                    match.Score);
            })
            .ToArray();

        var top = matches[0];
        var runnerUpScore = matches.Length > 1 ? matches[1].Score : 0;
        var margin = top.Score - runnerUpScore;
        var intent = _catalog.GetRequiredIntent(top.IntentKey);

        if (top.Score >= intent.AcceptThreshold && margin >= intent.MinimumMargin)
        {
            return new SemanticClassificationResult<TLabel>(
                top.Label,
                SemanticClassificationDecision.Accepted,
                top.Score,
                margin,
                top.IntentKey,
                top.Phrase,
                matches,
                Array.Empty<string>());
        }

        if (top.Score >= intent.WeakThreshold)
        {
            return new SemanticClassificationResult<TLabel>(
                null,
                SemanticClassificationDecision.WeakMatch,
                top.Score,
                margin,
                top.IntentKey,
                top.Phrase,
                matches,
                Array.Empty<string>());
        }

        return new SemanticClassificationResult<TLabel>(
            null,
            SemanticClassificationDecision.Rejected,
            top.Score,
            margin,
            top.IntentKey,
            top.Phrase,
            matches,
            Array.Empty<string>());
    }
}

using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticClassifier<TLabel> : ISemanticClassifier<TLabel>
    where TLabel : struct, Enum
{
    private readonly SemanticIntentRegistry<TLabel> _registry;
    private readonly SemanticTextRanker _ranker;
    private readonly IReadOnlyDictionary<string, SemanticIntentPhrase<TLabel>> _phrasesByCandidateKey;
    private readonly ISemanticGuardDetector<TLabel>? _guardDetector;
    private readonly SemanticClassifierOptions _options;

    private SemanticClassifier(
        SemanticIntentRegistry<TLabel> registry,
        SemanticTextRanker ranker,
        IReadOnlyDictionary<string, SemanticIntentPhrase<TLabel>> phrasesByCandidateKey,
        ISemanticGuardDetector<TLabel>? guardDetector,
        SemanticClassifierOptions options)
    {
        _registry = registry;
        _ranker = ranker;
        _phrasesByCandidateKey = phrasesByCandidateKey;
        _guardDetector = guardDetector;
        _options = options;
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

        var phrases = EnumerateIntentPhrases(registry).ToArray();
        var candidates = phrases.Select(phrase => new SemanticTextCandidate(
            phrase.CandidateKey,
            phrase.Phrase));
        var ranker = await SemanticTextRanker.CreateAsync(candidates, embeddingGenerator, cancellationToken);
        var phrasesByCandidateKey = phrases.ToDictionary(phrase => phrase.CandidateKey, StringComparer.Ordinal);

        return new SemanticClassifier<TLabel>(
            registry,
            ranker,
            phrasesByCandidateKey,
            guardDetector,
            options ?? new SemanticClassifierOptions());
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

        var guardHit = _guardDetector?.DetectDecisiveGuard(normalizedText, _registry);
        if (guardHit is not null)
        {
            if (!guardHit.Label.HasValue)
            {
                return SemanticClassificationResult<TLabel>.Unknown(guardHits: [$"{guardHit.Category}:{guardHit.Phrase}"]);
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

        var rankedMatches = await _ranker.RankAsync(request.Text, _options.MaxMatches, cancellationToken);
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
        var intent = _registry.GetRequiredIntent(top.IntentKey);
        var acceptThreshold = intent.AcceptThreshold ?? _registry.DefaultAcceptThreshold;
        var weakThreshold = intent.WeakThreshold ?? _registry.DefaultWeakThreshold;
        var minimumMargin = intent.MinimumMargin ?? _registry.DefaultMinimumMargin;

        if (top.Score >= acceptThreshold && margin >= minimumMargin)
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

        if (top.Score >= weakThreshold)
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

    private static IEnumerable<SemanticIntentPhrase<TLabel>> EnumerateIntentPhrases(
        SemanticIntentRegistry<TLabel> registry)
    {
        var candidateIndex = 0;
        foreach (var intent in registry.Intents)
        {
            foreach (var phrase in intent.CanonicalPhrases
                         .Concat(intent.PositiveTerms)
                         .Where(phrase => !string.IsNullOrWhiteSpace(phrase))
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                yield return new SemanticIntentPhrase<TLabel>(
                    $"intent:{candidateIndex++}",
                    intent.IntentKey,
                    intent.Label,
                    phrase);
            }
        }
    }

    private sealed record SemanticIntentPhrase<T>(
        string CandidateKey,
        string IntentKey,
        T Label,
        string Phrase)
        where T : struct, Enum;
}

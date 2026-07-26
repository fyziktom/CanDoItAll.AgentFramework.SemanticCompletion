using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionClassifier : IAgentSemanticCompletionDriver
{
    private readonly ISemanticClassifier<AgentSemanticCompletionStatus> _semanticClassifier;
    private readonly IAgentSemanticCompletionGuardDetector _guardDetector;
    private readonly AgentSemanticCompletionStructuredStatusReader _structuredStatusReader;

    public AgentSemanticCompletionClassifier(
        ISemanticClassifier<AgentSemanticCompletionStatus> semanticClassifier,
        IAgentSemanticCompletionGuardDetector guardDetector,
        AgentSemanticCompletionStructuredStatusReader? structuredStatusReader = null)
    {
        ArgumentNullException.ThrowIfNull(semanticClassifier);
        ArgumentNullException.ThrowIfNull(guardDetector);

        _semanticClassifier = semanticClassifier;
        _guardDetector = guardDetector;
        _structuredStatusReader =
            structuredStatusReader ?? new AgentSemanticCompletionStructuredStatusReader();
    }

    public static async ValueTask<AgentSemanticCompletionClassifier> CreateAsync(
        AgentSemanticCompletionIntentRegistry registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        AgentSemanticCompletionClassifierOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return await CreateAsync(
            registry,
            embeddingGenerator,
            new AgentSemanticCompletionGuardDetector(registry),
            options,
            cancellationToken).ConfigureAwait(false);
    }

    internal static async ValueTask<AgentSemanticCompletionClassifier> CreateAsync(
        AgentSemanticCompletionIntentRegistry registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        IAgentSemanticCompletionGuardDetector guardDetector,
        AgentSemanticCompletionClassifierOptions? options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(embeddingGenerator);
        ArgumentNullException.ThrowIfNull(guardDetector);

        // Semantic intent DTOs are copied before the first await.
        var semanticRegistry = AgentSemanticCompletionSemanticCatalogAdapter.Create(registry);
        var semanticClassifier = await SemanticClassifier<AgentSemanticCompletionStatus>.CreateAsync(
            semanticRegistry,
            embeddingGenerator,
            options: new SemanticClassifierOptions
            {
                MaxMatches = options?.MaxMatches ?? new AgentSemanticCompletionClassifierOptions().MaxMatches,
            },
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return new AgentSemanticCompletionClassifier(
            semanticClassifier,
            guardDetector);
    }

    public async ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
        AgentSemanticCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedText = TextNormalizer.Normalize(request.Text);
        if (string.IsNullOrEmpty(normalizedText))
        {
            return AgentSemanticCompletionResult.Unknown(guardHits: ["empty_text"]);
        }

        var guardHit = _guardDetector.DetectDecisiveGuard(normalizedText);
        if (guardHit is not null)
        {
            if (guardHit.Status == AgentSemanticCompletionStatus.Unknown)
            {
                return AgentSemanticCompletionResult.Unknown(
                    guardHits: [$"{guardHit.Category}:{guardHit.Phrase}"]);
            }

            return AgentSemanticCompletionResultMapper.CreateDecisive(
                guardHit.Status,
                $"guard:{guardHit.Category}",
                guardHit.Phrase,
                $"{guardHit.Category}:{guardHit.Phrase}");
        }

        if (_structuredStatusReader.TryRead(
            request.Text,
            out var structuredStatus,
            out var structuredPhrase))
        {
            return AgentSemanticCompletionResultMapper.CreateDecisive(
                structuredStatus,
                "structured_status",
                structuredPhrase,
                $"structured_status:{structuredPhrase}");
        }

        var semanticResult = await _semanticClassifier
            .ClassifyAsync(new SemanticClassificationRequest(request.Text), cancellationToken)
            .ConfigureAwait(false);

        return AgentSemanticCompletionResultMapper.Map(semanticResult);
    }
}

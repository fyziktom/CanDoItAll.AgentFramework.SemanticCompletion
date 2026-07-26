using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.DependencyInjection;

internal sealed class AsyncLazyAgentSemanticCompletionDriver
    : IAgentSemanticCompletionDriver
{
    private readonly Lazy<Task<IAgentSemanticCompletionDriver>> _driver;

    public AsyncLazyAgentSemanticCompletionDriver(
        AgentSemanticCompletionIntentRegistry registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        IAgentSemanticCompletionGuardDetector guardDetector,
        AgentSemanticCompletionClassifierOptions options)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(embeddingGenerator);
        ArgumentNullException.ThrowIfNull(guardDetector);
        ArgumentNullException.ThrowIfNull(options);

        var optionsSnapshot = new AgentSemanticCompletionClassifierOptions
        {
            MaxMatches = options.MaxMatches,
        };

        _driver = new Lazy<Task<IAgentSemanticCompletionDriver>>(
            async () => await AgentSemanticCompletionClassifier.CreateAsync(
                registry,
                embeddingGenerator,
                guardDetector,
                optionsSnapshot,
                CancellationToken.None).ConfigureAwait(false),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public async ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
        AgentSemanticCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var driver = await _driver.Value
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);
        return await driver.ClassifyAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

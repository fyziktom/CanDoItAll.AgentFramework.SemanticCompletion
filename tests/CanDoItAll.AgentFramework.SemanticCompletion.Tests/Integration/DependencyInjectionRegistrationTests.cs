using System.Collections.Concurrent;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.DependencyInjection;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using Microsoft.Extensions.DependencyInjection;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Integration;

public sealed class DependencyInjectionRegistrationTests
{
    [Fact]
    public async Task AddAgentSemanticCompletionDriver_RegistersResolvableDriver()
    {
        var registry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-intents.json"));
        var services = new ServiceCollection();

        services.AddAgentSemanticCompletionDriver(registry);

        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IAgentSemanticCompletionDriver>();
        var result = await driver.ClassifyAsync(new AgentSemanticCompletionRequest("work done"));

        Assert.Equal(AgentSemanticCompletionStatus.Completed, result.Status);
    }

    [Fact]
    public void AddAgentSemanticCompletionDriver_DoesNotGenerateEmbeddingsDuringResolution()
    {
        var embeddings = new CountingEmbeddingGenerator();
        var services = new ServiceCollection();
        services.AddSingleton<IAgentTextEmbeddingGenerator>(embeddings);
        services.AddAgentSemanticCompletionDriver(CreateSmallRegistry());

        using var provider = services.BuildServiceProvider();
        _ = provider.GetRequiredService<IAgentSemanticCompletionDriver>();

        Assert.Equal(0, embeddings.TotalCount);
    }

    [Fact]
    public async Task AddAgentSemanticCompletionDriver_ConcurrentFirstUseInitializesCandidatesOnce()
    {
        var embeddings = new CountingEmbeddingGenerator();
        var services = new ServiceCollection();
        services.AddSingleton<IAgentTextEmbeddingGenerator>(embeddings);
        services.AddAgentSemanticCompletionDriver(CreateSmallRegistry());

        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IAgentSemanticCompletionDriver>();
        var tasks = Enumerable.Range(0, 12)
            .Select(_ => driver
                .ClassifyAsync(new AgentSemanticCompletionRequest("opaque query"))
                .AsTask())
            .ToArray();

        await Task.WhenAll(tasks);

        Assert.Equal(1, embeddings.GetCount("candidate phrase"));
        Assert.Equal(12, embeddings.GetCount("opaque query"));
    }

    [Fact]
    public void AddAgentSemanticCompletionDriver_PreservesPreRegisteredEmbeddingProvider()
    {
        var embeddings = new CountingEmbeddingGenerator();
        var services = new ServiceCollection();
        services.AddSingleton<IAgentTextEmbeddingGenerator>(embeddings);

        services.AddAgentSemanticCompletionDriver(CreateSmallRegistry());

        using var provider = services.BuildServiceProvider();
        Assert.Same(
            embeddings,
            provider.GetRequiredService<IAgentTextEmbeddingGenerator>());
    }

    [Fact]
    public async Task AddAgentSemanticCompletionDriver_PreservesPreRegisteredGuardDetector()
    {
        var guardDetector = new RefusingGuardDetector();
        var services = new ServiceCollection();
        services.AddSingleton<IAgentSemanticCompletionGuardDetector>(guardDetector);
        services.AddAgentSemanticCompletionDriver(CreateSmallRegistry());

        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IAgentSemanticCompletionDriver>();
        var result = await driver.ClassifyAsync(
            new AgentSemanticCompletionRequest("opaque query"));

        Assert.Same(
            guardDetector,
            provider.GetRequiredService<IAgentSemanticCompletionGuardDetector>());
        Assert.Equal(AgentSemanticCompletionStatus.Refused, result.Status);
        Assert.Equal("guard:custom", result.MatchedIntentKey);
    }

    private static AgentSemanticCompletionIntentRegistry CreateSmallRegistry()
    {
        return new AgentSemanticCompletionIntentRegistry
        {
            DefaultAcceptThreshold = 0.5f,
            DefaultWeakThreshold = 0.25f,
            DefaultMinimumMargin = 0,
            Intents =
            [
                new AgentSemanticCompletionIntent
                {
                    IntentKey = "candidate",
                    Status = AgentSemanticCompletionStatus.Completed,
                    CanonicalPhrases = ["candidate phrase"],
                },
            ],
        };
    }

    private sealed class CountingEmbeddingGenerator : IAgentTextEmbeddingGenerator
    {
        private readonly ConcurrentDictionary<string, int> _counts =
            new(StringComparer.Ordinal);

        public int TotalCount => _counts.Values.Sum();

        public int GetCount(string text)
            => _counts.TryGetValue(text, out var count) ? count : 0;

        public ValueTask<AgentTextEmbedding> GenerateAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _counts.AddOrUpdate(text, 1, static (_, count) => count + 1);
            return ValueTask.FromResult(
                new AgentTextEmbedding(text, [1f, 0f]));
        }
    }

    private sealed class RefusingGuardDetector
        : IAgentSemanticCompletionGuardDetector
    {
        public AgentSemanticCompletionGuardHit? DetectDecisiveGuard(
            string normalizedText)
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Refused,
                "custom",
                normalizedText);
        }
    }
}

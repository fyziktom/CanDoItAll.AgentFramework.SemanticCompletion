using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Integration;

public sealed class PreparedBenchmarkIntegrationTests
{
    [Fact]
    public async Task PreparedBenchmark_PassesConfiguredThresholds()
    {
        var registry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-intents.json"));
        var classifier = await AgentSemanticCompletionClassifier.CreateAsync(
            registry,
            new LocalHashingAgentTextEmbeddingGenerator(new LocalHashingAgentTextEmbeddingOptions()));
        var cases = await AgentSemanticCompletionBenchmarkRunner.LoadCasesAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-benchmark.jsonl"));
        var thresholds = await AgentSemanticCompletionBenchmarkRunner.LoadThresholdsAsync(
            TestDataPaths.GetSandboxDataPath("benchmark-thresholds.json"));

        var report = await new AgentSemanticCompletionBenchmarkRunner(classifier).RunAsync(cases);

        Assert.Empty(report.GetThresholdFailures(thresholds));
        Assert.Equal(109, report.TotalCases);
        Assert.Equal(1, report.Accuracy, precision: 6);
        Assert.Equal(0, report.HardNegativeFalseCompleted);
    }
}

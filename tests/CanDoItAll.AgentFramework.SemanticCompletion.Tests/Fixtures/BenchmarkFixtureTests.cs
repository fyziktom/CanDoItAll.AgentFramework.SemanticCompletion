using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Fixtures;

public sealed class BenchmarkFixtureTests
{
    [Fact]
    public async Task PreparedBenchmarkFixture_LoadsAllRows_WithHardNegatives()
    {
        var cases = await AgentSemanticCompletionBenchmarkRunner.LoadCasesAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-benchmark.jsonl"));

        Assert.Equal(111, cases.Count);
        Assert.Equal(42, cases.Count(testCase => testCase.IsHardNegative));
        Assert.Contains(cases, testCase => testCase.ExpectedStatus == AgentSemanticCompletionStatus.Completed);
        Assert.Contains(cases, testCase => testCase.ExpectedStatus == AgentSemanticCompletionStatus.Unknown);
    }

    [Fact]
    public async Task PreparedIntentFixture_LoadsAllStatuses()
    {
        var registry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-intents.json"));

        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Completed);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Failed);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Blocked);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.NeedsHumanInput);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.InProgress);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Refused);
    }
}

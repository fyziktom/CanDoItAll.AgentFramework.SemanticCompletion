using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Intents;

public sealed class AgentSemanticCompletionDefaultIntentsTests
{
    [Fact]
    public void CreateCanDoItAllRegistry_LoadsEmbeddedDefaults()
    {
        var registry = AgentSemanticCompletionDefaultIntents.CreateCanDoItAllRegistry();

        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Completed);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Failed);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Blocked);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.NeedsHumanInput);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.InProgress);
        Assert.Contains(registry.Intents, intent => intent.Status == AgentSemanticCompletionStatus.Refused);
        Assert.Contains(registry.Intents.SelectMany(intent => intent.CanonicalPhrases), phrase => phrase == "finalizer submitted process step outcome");
        Assert.Contains(registry.GuardPhrases.Failure, phrase => phrase == "finalizer missing");
        Assert.Contains(registry.GuardPhrases.NeedsHumanInput, phrase => phrase == "human escalation");
    }

    [Fact]
    public async Task CanDoItAllRegistry_PassesPreparedBenchmark()
    {
        var registry = AgentSemanticCompletionDefaultIntents.CreateCanDoItAllRegistry();
        var classifier = await AgentSemanticCompletionClassifier.CreateAsync(
            registry,
            new LocalHashingAgentTextEmbeddingGenerator(new LocalHashingAgentTextEmbeddingOptions()));
        var cases = await AgentSemanticCompletionBenchmarkRunner.LoadCasesAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-benchmark.jsonl"));
        var thresholds = await AgentSemanticCompletionBenchmarkRunner.LoadThresholdsAsync(
            TestDataPaths.GetSandboxDataPath("benchmark-thresholds.json"));

        var report = await new AgentSemanticCompletionBenchmarkRunner(classifier).RunAsync(cases);

        Assert.Empty(report.GetThresholdFailures(thresholds));
        Assert.Equal(111, report.TotalCases);
        Assert.Equal(0, report.HardNegativeFalseCompleted);
    }

    [Fact]
    public async Task SandboxIntentFixture_MatchesEmbeddedDefaultIntentKeys()
    {
        var defaultRegistry = AgentSemanticCompletionDefaultIntents.CreateCanDoItAllRegistry();
        var sandboxRegistry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-intents.json"));

        Assert.Equal(
            defaultRegistry.Intents.Select(intent => intent.IntentKey).OrderBy(intentKey => intentKey, StringComparer.Ordinal),
            sandboxRegistry.Intents.Select(intent => intent.IntentKey).OrderBy(intentKey => intentKey, StringComparer.Ordinal));

        foreach (var defaultIntent in defaultRegistry.Intents)
        {
            var sandboxIntent = sandboxRegistry.GetRequiredIntent(defaultIntent.IntentKey);
            Assert.Equal(defaultIntent.Status, sandboxIntent.Status);
            Assert.Equal(Sort(defaultIntent.CanonicalPhrases), Sort(sandboxIntent.CanonicalPhrases));
            Assert.Equal(Sort(defaultIntent.PositiveTerms), Sort(sandboxIntent.PositiveTerms));
            Assert.Equal(Sort(defaultIntent.NegativeGuards), Sort(sandboxIntent.NegativeGuards));
        }

        Assert.Equal(Sort(defaultRegistry.GuardPhrases.Failure), Sort(sandboxRegistry.GuardPhrases.Failure));
        Assert.Equal(Sort(defaultRegistry.GuardPhrases.Blocked), Sort(sandboxRegistry.GuardPhrases.Blocked));
        Assert.Equal(Sort(defaultRegistry.GuardPhrases.NeedsHumanInput), Sort(sandboxRegistry.GuardPhrases.NeedsHumanInput));
        Assert.Equal(Sort(defaultRegistry.GuardPhrases.Refusal), Sort(sandboxRegistry.GuardPhrases.Refusal));
        Assert.Equal(Sort(defaultRegistry.GuardPhrases.CompletionNegation), Sort(sandboxRegistry.GuardPhrases.CompletionNegation));
    }

    private static IReadOnlyList<string> Sort(IEnumerable<string> values)
    {
        return values.OrderBy(value => value, StringComparer.Ordinal).ToArray();
    }
}

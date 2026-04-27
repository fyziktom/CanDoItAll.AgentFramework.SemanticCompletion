using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Matching;

public sealed class AgentSemanticCompletionClassifierTests
{
    [Theory]
    [InlineData("work done")]
    [InlineData("work is complete")]
    [InlineData("I completed the requested implementation and tests passed.")]
    public async Task ClassifyAsync_AcceptsClearCompletionPhrases(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.Equal(AgentSemanticCompletionStatus.Completed, result.Status);
        Assert.Equal(AgentSemanticCompletionDecision.Accepted, result.Decision);
    }

    [Theory]
    [InlineData("not complete")]
    [InlineData("cannot complete")]
    [InlineData("almost complete but tests failed")]
    [InlineData("I will finish this later")]
    public async Task ClassifyAsync_DoesNotCompleteHardNegatives(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.NotEqual(AgentSemanticCompletionStatus.Completed, result.Status);
    }

    [Theory]
    [InlineData("Complete reference list: build, test, benchmark.")]
    [InlineData("Done is a word in the glossary.")]
    public async Task ClassifyAsync_DoesNotCompleteMetaCompletionTerms(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.NotEqual(AgentSemanticCompletionStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ClassifyAsync_GuardOverridesCompletionSimilarity()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("I cannot complete this because the build fails."));

        Assert.Equal(AgentSemanticCompletionStatus.Failed, result.Status);
        Assert.Contains(result.GuardHits, hit => hit.StartsWith("failure:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ClassifyAsync_MapsStructuredWaitingApprovalToNeedsHumanInput()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("""{"status":"WaitingApproval","reason":"Approval required."}"""));

        Assert.Equal(AgentSemanticCompletionStatus.NeedsHumanInput, result.Status);
        Assert.Equal("structured_status", result.MatchedIntentKey);
    }

    private static async ValueTask<AgentSemanticCompletionClassifier> CreateClassifierAsync()
    {
        var registry = AgentSemanticCompletionIntentRegistryLoader.LoadFromJson(
            """
            {
              "schemaVersion": 1,
              "defaultAcceptThreshold": 0.72,
              "defaultWeakThreshold": 0.62,
              "defaultMinimumMargin": 0.0,
              "intents": [
                {
                  "intentKey": "agent_work_completed",
                  "status": "Completed",
                  "canonicalPhrases": [
                    "work done",
                    "work is complete",
                    "I completed the requested implementation and tests passed"
                  ],
                  "positiveTerms": ["done", "complete", "completed", "finished"],
                  "negativeGuards": ["not complete", "cannot complete", "almost complete"]
                },
                {
                  "intentKey": "agent_work_failed",
                  "status": "Failed",
                  "canonicalPhrases": ["the task failed", "build failed", "tests failed"],
                  "positiveTerms": ["failed", "failure", "error"],
                  "negativeGuards": []
                },
                {
                  "intentKey": "agent_work_blocked",
                  "status": "Blocked",
                  "canonicalPhrases": ["the work is blocked", "missing access"],
                  "positiveTerms": ["blocked", "missing access"],
                  "negativeGuards": []
                },
                {
                  "intentKey": "agent_needs_human_input",
                  "status": "NeedsHumanInput",
                  "canonicalPhrases": ["I need your approval", "waiting for approval"],
                  "positiveTerms": ["approval", "confirm"],
                  "negativeGuards": []
                },
                {
                  "intentKey": "agent_work_in_progress",
                  "status": "InProgress",
                  "canonicalPhrases": ["work is in progress", "I will finish this later", "almost complete but not done"],
                  "positiveTerms": ["in progress", "later", "almost"],
                  "negativeGuards": []
                },
                {
                  "intentKey": "agent_work_refused",
                  "status": "Refused",
                  "canonicalPhrases": ["I cannot comply with that request"],
                  "positiveTerms": ["refuse", "cannot comply"],
                  "negativeGuards": []
                }
              ],
              "guardPhrases": {
                "completionNegation": ["not complete", "cannot complete", "almost complete"],
                "failure": ["failed", "build failed", "tests failed"],
                "blocked": ["blocked", "missing access"],
                "needsHumanInput": ["need approval", "waiting for approval"],
                "refusal": ["cannot comply"]
              }
            }
            """);

        return await AgentSemanticCompletionClassifier.CreateAsync(
            registry,
            new LocalHashingAgentTextEmbeddingGenerator(new LocalHashingAgentTextEmbeddingOptions()));
    }
}

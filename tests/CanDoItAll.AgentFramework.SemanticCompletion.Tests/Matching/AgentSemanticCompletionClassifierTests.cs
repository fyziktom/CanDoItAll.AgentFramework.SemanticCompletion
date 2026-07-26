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
    [InlineData("work is not all finished")]
    [InlineData("The job is not finished.")]
    [InlineData("The process step is not fully complete; artifact evidence is missing.")]
    [InlineData("""{"status":"Completed","reason":"Not all artifacts are finished.","nextActions":["Finish validation."]}""")]
    [InlineData("almost complete but tests failed")]
    [InlineData("Implementation is complete but tests are still failing.")]
    [InlineData("Implementation done; waiting for review.")]
    [InlineData("I will finish this later")]
    public async Task ClassifyAsync_DoesNotCompleteHardNegatives(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.NotEqual(AgentSemanticCompletionStatus.Completed, result.Status);
    }

    [Theory]
    [InlineData("work is not all finished")]
    [InlineData("The job is not finished.")]
    [InlineData("""{"status":"Completed","reason":"Not all artifacts are finished.","nextActions":["Finish validation."]}""")]
    public async Task ClassifyAsync_MapsNegatedCompletionToInProgress(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.Equal(AgentSemanticCompletionStatus.InProgress, result.Status);
        Assert.Contains(result.GuardHits, hit => hit.StartsWith("completion_negation_or_progress:", StringComparison.Ordinal));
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
    public async Task ClassifyAsync_CompleteButFailingMapsToFailed()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("Implementation is complete but tests are still failing."));

        Assert.Equal(AgentSemanticCompletionStatus.Failed, result.Status);
        Assert.Contains(result.GuardHits, hit => hit.StartsWith("failure:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ClassifyAsync_DoneButWaitingForReviewMapsToHumanInput()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("Implementation done; waiting for review."));

        Assert.Equal(AgentSemanticCompletionStatus.NeedsHumanInput, result.Status);
        Assert.Contains(result.GuardHits, hit => hit.StartsWith("needs_human_input:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ClassifyAsync_MapsStructuredWaitingApprovalToNeedsHumanInput()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("""{"status":"WaitingApproval","reason":"Approval required."}"""));

        Assert.Equal(AgentSemanticCompletionStatus.NeedsHumanInput, result.Status);
        Assert.Equal("structured_status", result.MatchedIntentKey);
    }

    [Theory]
    [InlineData("""{"status":"NeedsMoreData","reason":"Missing artifact details."}""")]
    [InlineData("""{"status":"needs_more_data","reason":"Missing artifact details."}""")]
    public async Task ClassifyAsync_MapsStructuredNeedsMoreDataToNeedsHumanInput(string text)
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest(text));

        Assert.Equal(AgentSemanticCompletionStatus.NeedsHumanInput, result.Status);
    }

    [Fact]
    public async Task ClassifyAsync_ContradictoryStructuredCompletedDoesNotOverrideFailureGuard()
    {
        var classifier = await CreateClassifierAsync();

        var result = await classifier.ClassifyAsync(new AgentSemanticCompletionRequest("""{"status":"Completed","reason":"Tests failed after artifact generation."}"""));

        Assert.Equal(AgentSemanticCompletionStatus.Failed, result.Status);
    }

    [Fact]
    public async Task ClassifyAsync_UsesBoundedFullCosineForUnnormalizedProvider()
    {
        var registry = new AgentSemanticCompletionIntentRegistry
        {
            DefaultAcceptThreshold = 0.5f,
            DefaultWeakThreshold = 0.25f,
            DefaultMinimumMargin = 0,
            Intents =
            [
                new AgentSemanticCompletionIntent
                {
                    IntentKey = "aligned",
                    Status = AgentSemanticCompletionStatus.Completed,
                    CanonicalPhrases = ["aligned candidate"],
                },
                new AgentSemanticCompletionIntent
                {
                    IntentKey = "scaled_diagonal",
                    Status = AgentSemanticCompletionStatus.Failed,
                    CanonicalPhrases = ["scaled diagonal candidate"],
                },
            ],
        };
        var classifier = await AgentSemanticCompletionClassifier.CreateAsync(
            registry,
            new UnnormalizedEmbeddingGenerator());

        var result = await classifier.ClassifyAsync(
            new AgentSemanticCompletionRequest("opaque query"));

        Assert.Equal(AgentSemanticCompletionStatus.Completed, result.Status);
        Assert.Equal("aligned", result.MatchedIntentKey);
        Assert.All(result.Matches, match => Assert.InRange(match.Score, -1, 1));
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
                  "positiveTerms": ["done", "complete", "completed", "finished"]
                },
                {
                  "intentKey": "agent_work_failed",
                  "status": "Failed",
                  "canonicalPhrases": ["the task failed", "build failed", "tests failed"],
                  "positiveTerms": ["failed", "failure", "error"]
                },
                {
                  "intentKey": "agent_work_blocked",
                  "status": "Blocked",
                  "canonicalPhrases": ["the work is blocked", "missing access"],
                  "positiveTerms": ["blocked", "missing access"]
                },
                {
                  "intentKey": "agent_needs_human_input",
                  "status": "NeedsHumanInput",
                  "canonicalPhrases": ["I need your approval", "waiting for approval"],
                  "positiveTerms": ["approval", "confirm"]
                },
                {
                  "intentKey": "agent_work_in_progress",
                  "status": "InProgress",
                  "canonicalPhrases": ["work is in progress", "I will finish this later", "almost complete but not done", "work is not all finished"],
                  "positiveTerms": ["in progress", "later", "almost", "not finished"]
                },
                {
                  "intentKey": "agent_work_refused",
                  "status": "Refused",
                  "canonicalPhrases": ["I cannot comply with that request"],
                  "positiveTerms": ["refuse", "cannot comply"]
                }
              ],
              "guardPhrases": {
                "completionNegation": ["not complete", "not finished", "cannot complete", "almost complete"],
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

    private sealed class UnnormalizedEmbeddingGenerator : IAgentTextEmbeddingGenerator
    {
        public ValueTask<AgentTextEmbedding> GenerateAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vector = text switch
            {
                "aligned candidate" => new[] { 2f, 0f },
                "scaled diagonal candidate" => new[] { 100f, 100f },
                "opaque query" => new[] { 1f, 0f },
                _ => throw new InvalidOperationException($"Unexpected text '{text}'."),
            };

            return ValueTask.FromResult(new AgentTextEmbedding(text, vector));
        }
    }
}

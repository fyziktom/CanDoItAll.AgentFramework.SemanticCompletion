using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Matching;

public sealed class AgentSemanticCompletionGuardDetectorTests
{
    [Fact]
    public void DetectDecisiveGuard_UsesDeclaredHardNegativePrecedence()
    {
        var detector = new AgentSemanticCompletionGuardDetector(
            new AgentSemanticCompletionIntentRegistry
            {
                GuardPhrases = new AgentSemanticCompletionGuardPhrases
                {
                    Refusal = ["cannot comply"],
                    NeedsHumanInput = ["approval required"],
                    Failure = ["tests failed"],
                },
            });

        var hit = detector.DetectDecisiveGuard(
            TextNormalizer.Normalize(
                "I cannot comply; approval is required and tests failed, although the task is complete."));

        Assert.NotNull(hit);
        Assert.Equal(AgentSemanticCompletionStatus.Refused, hit.Status);
        Assert.Equal("refusal", hit.Category);
    }

    [Fact]
    public void DetectDecisiveGuard_EvaluatesCustomRulesInConstructorOrder()
    {
        IAgentSemanticCompletionGuardRule[] rules =
        [
            new StubGuardRule(AgentSemanticCompletionStatus.Blocked, "first"),
            new StubGuardRule(AgentSemanticCompletionStatus.Completed, "second"),
        ];
        var detector = new AgentSemanticCompletionGuardDetector(
            new AgentSemanticCompletionIntentRegistry(),
            rules);

        var hit = detector.DetectDecisiveGuard("opaque text");

        Assert.NotNull(hit);
        Assert.Equal(AgentSemanticCompletionStatus.Blocked, hit.Status);
        Assert.Equal("first", hit.Category);
    }

    private sealed class StubGuardRule(
        AgentSemanticCompletionStatus status,
        string category)
        : IAgentSemanticCompletionGuardRule
    {
        public AgentSemanticCompletionGuardHit? Evaluate(
            string normalizedText,
            AgentSemanticCompletionGuardPolicy policy)
        {
            return new AgentSemanticCompletionGuardHit(
                status,
                category,
                normalizedText);
        }
    }
}

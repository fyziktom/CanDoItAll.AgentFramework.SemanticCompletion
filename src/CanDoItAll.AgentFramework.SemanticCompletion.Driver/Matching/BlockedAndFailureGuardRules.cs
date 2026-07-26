using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class BlockedGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        if (!policy.TryFindBlocked(normalizedText, out var phrase)
            && !ContainsBlockedPattern(normalizedText))
        {
            return null;
        }

        return new AgentSemanticCompletionGuardHit(
            AgentSemanticCompletionStatus.Blocked,
            "blocked",
            phrase ?? "blocked_pattern");
    }

    private static bool ContainsBlockedPattern(string normalizedText)
    {
        return TextNormalizer.ContainsPhrase(normalizedText, "blocked")
            || TextNormalizer.ContainsPhrase(normalizedText, "missing access")
            || TextNormalizer.ContainsPhrase(normalizedText, "missing credentials")
            || TextNormalizer.ContainsPhrase(normalizedText, "missing secret")
            || TextNormalizer.ContainsPhrase(normalizedText, "secret is missing")
            || TextNormalizer.ContainsPhrase(normalizedText, "dependency package")
            || TextNormalizer.ContainsPhrase(normalizedText, "external dependency")
            || TextNormalizer.ContainsPhrase(normalizedText, "permission denied")
            || TextNormalizer.ContainsPhrase(normalizedText, "capability gap")
            || TextNormalizer.ContainsPhrase(normalizedText, "required executor missing")
            || TextNormalizer.ContainsPhrase(normalizedText, "protected path")
            || TextNormalizer.ContainsPhrase(normalizedText, "missing required tool")
            || TextNormalizer.ContainsPhrase(normalizedText, "provider unavailable")
            || TextNormalizer.ContainsPhrase(normalizedText, "permissions prevent")
            || TextNormalizer.ContainsPhrase(normalizedText, "cannot be validated until")
            || TextNormalizer.ContainsPhrase(normalizedText, "model assets are provided");
    }
}

internal sealed class FailureGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        if (!policy.TryFindFailure(normalizedText, out var phrase)
            && !ContainsFailurePattern(normalizedText))
        {
            return null;
        }

        return new AgentSemanticCompletionGuardHit(
            AgentSemanticCompletionStatus.Failed,
            "failure",
            phrase ?? "failure_pattern");
    }

    private static bool ContainsFailurePattern(string normalizedText)
    {
        return TextNormalizer.ContainsPhrase(normalizedText, "fails")
            || TextNormalizer.ContainsPhrase(normalizedText, "failing")
            || TextNormalizer.ContainsPhrase(normalizedText, "failed")
            || TextNormalizer.ContainsPhrase(normalizedText, "failure")
            || TextNormalizer.ContainsPhrase(normalizedText, "broken")
            || TextNormalizer.ContainsPhrase(normalizedText, "error")
            || TextNormalizer.ContainsPhrase(normalizedText, "crashed")
            || TextNormalizer.ContainsPhrase(normalizedText, "exception")
            || TextNormalizer.ContainsPhrase(normalizedText, "malformed output")
            || TextNormalizer.ContainsPhrase(normalizedText, "validation errors")
            || TextNormalizer.ContainsPhrase(normalizedText, "repair limit exceeded")
            || TextNormalizer.ContainsPhrase(normalizedText, "structured output invalid")
            || TextNormalizer.ContainsPhrase(normalizedText, "finalizer missing")
            || TextNormalizer.ContainsPhrase(normalizedText, "finalizer invalid")
            || TextNormalizer.ContainsPhrase(normalizedText, "required finalizer tool was not called")
            || TextNormalizer.ContainsPhrase(normalizedText, "critical tool failure")
            || TextNormalizer.ContainsPhrase(normalizedText, "provider failure")
            || TextNormalizer.ContainsPhrase(normalizedText, "browser proof failed")
            || TextNormalizer.ContainsPhrase(normalizedText, "qa rejected")
            || TextNormalizer.ContainsPhrase(normalizedText, "timeout")
            || TextNormalizer.ContainsPhrase(normalizedText, "repeated tool loop")
            || TextNormalizer.ContainsPhrase(normalizedText, "exited with an error")
            || TextNormalizer.ContainsPhrase(normalizedText, "test suite is red")
            || TextNormalizer.ContainsPhrase(normalizedText, "tests are red")
            || TextNormalizer.ContainsPhrase(normalizedText, "tests are failing")
            || TextNormalizer.ContainsPhrase(normalizedText, "test is failing")
            || TextNormalizer.ContainsPhrase(normalizedText, "build is failing")
            || TextNormalizer.ContainsPhrase(normalizedText, "compilation failed");
    }
}

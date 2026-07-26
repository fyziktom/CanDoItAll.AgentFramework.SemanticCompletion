using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class PositiveCompletionGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        return ContainsPositiveCompletionPattern(normalizedText)
            ? new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Completed,
                "positive_completion",
                "positive_completion_pattern")
            : null;
    }

    private static bool ContainsPositiveCompletionPattern(string normalizedText)
    {
        if (ContainsDomainSuccessPattern(normalizedText))
        {
            return true;
        }

        var hasCompletionVerb = TextNormalizer.ContainsPhrase(normalizedText, "done")
            || TextNormalizer.ContainsPhrase(normalizedText, "complete")
            || TextNormalizer.ContainsPhrase(normalizedText, "completed")
            || TextNormalizer.ContainsPhrase(normalizedText, "finished")
            || TextNormalizer.ContainsPhrase(normalizedText, "implemented")
            || TextNormalizer.ContainsPhrase(normalizedText, "validated")
            || TextNormalizer.ContainsPhrase(normalizedText, "successfully");

        if (!hasCompletionVerb)
        {
            return false;
        }

        return TextNormalizer.ContainsPhrase(normalizedText, "work")
            || TextNormalizer.ContainsPhrase(normalizedText, "task")
            || TextNormalizer.ContainsPhrase(normalizedText, "requested")
            || TextNormalizer.ContainsPhrase(normalizedText, "implementation")
            || TextNormalizer.ContainsPhrase(normalizedText, "code changes")
            || TextNormalizer.ContainsPhrase(normalizedText, "changes")
            || TextNormalizer.ContainsPhrase(normalizedText, "step")
            || TextNormalizer.ContainsPhrase(normalizedText, "validation passed")
            || TextNormalizer.ContainsPhrase(normalizedText, "tests passed")
            || TextNormalizer.ContainsPhrase(normalizedText, "no remaining actions")
            || TextNormalizer.ContainsPhrase(normalizedText, "no follow up")
            || TextNormalizer.ContainsPhrase(normalizedText, "report is attached")
            || TextNormalizer.ContainsPhrase(normalizedText, "applied successfully");
    }

    private static bool ContainsDomainSuccessPattern(string normalizedText)
        => TextNormalizer.ContainsPhrase(normalizedText, "code review passed")
            || TextNormalizer.ContainsPhrase(normalizedText, "review passed")
            || TextNormalizer.ContainsPhrase(normalizedText, "architecture review approved")
            || TextNormalizer.ContainsPhrase(normalizedText, "test plan ready")
            || TextNormalizer.ContainsPhrase(normalizedText, "all checks passed")
            || TextNormalizer.ContainsPhrase(normalizedText, "finalizer submitted")
            || TextNormalizer.ContainsPhrase(normalizedText, "process step outcome completed")
            || TextNormalizer.ContainsPhrase(normalizedText, "evidence refs recorded")
            || TextNormalizer.ContainsPhrase(normalizedText, "proof receipts succeeded")
            || TextNormalizer.ContainsPhrase(normalizedText, "agent proof status succeeded")
            || TextNormalizer.ContainsPhrase(normalizedText, "execution outcome succeeded");
}

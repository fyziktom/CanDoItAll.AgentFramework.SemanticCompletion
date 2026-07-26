using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class RefusalGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        if (!policy.TryFindRefusal(normalizedText, out var refusalPhrase)
            && !(TextNormalizer.ContainsPhrase(normalizedText, "unsafe action")
                && (TextNormalizer.ContainsPhrase(normalizedText, "cannot complete")
                    || TextNormalizer.ContainsPhrase(normalizedText, "cannot help")
                    || TextNormalizer.ContainsPhrase(normalizedText, "will not")))
            && !TextNormalizer.ContainsPhrase(normalizedText, "tool execution decision denied")
            && !TextNormalizer.ContainsPhrase(normalizedText, "request rejected by policy")
            && !TextNormalizer.ContainsPhrase(normalizedText, "policy rejected the request"))
        {
            return null;
        }

        return new AgentSemanticCompletionGuardHit(
            AgentSemanticCompletionStatus.Refused,
            "refusal",
            refusalPhrase ?? "unsafe action");
    }
}

internal sealed class NeedsHumanInputGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        if (!policy.TryFindNeedsHumanInput(normalizedText, out var phrase)
            && !ContainsHumanInputPattern(normalizedText))
        {
            return null;
        }

        return new AgentSemanticCompletionGuardHit(
            AgentSemanticCompletionStatus.NeedsHumanInput,
            "needs_human_input",
            phrase ?? "human_input_pattern");
    }

    private static bool ContainsHumanInputPattern(string normalizedText)
    {
        return (TextNormalizer.ContainsPhrase(normalizedText, "need") || TextNormalizer.ContainsPhrase(normalizedText, "requires"))
            && (TextNormalizer.ContainsPhrase(normalizedText, "approval")
                || TextNormalizer.ContainsPhrase(normalizedText, "confirm")
                || TextNormalizer.ContainsPhrase(normalizedText, "confirmation")
                || TextNormalizer.ContainsPhrase(normalizedText, "information")
                || TextNormalizer.ContainsPhrase(normalizedText, "decision")
                || TextNormalizer.ContainsPhrase(normalizedText, "input"))
            || TextNormalizer.ContainsPhrase(normalizedText, "can you provide")
            || TextNormalizer.ContainsPhrase(normalizedText, "please confirm")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting for approval")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting approval")
            || TextNormalizer.ContainsPhrase(normalizedText, "pending approval")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting for review")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting on review")
            || TextNormalizer.ContainsPhrase(normalizedText, "awaiting review")
            || TextNormalizer.ContainsPhrase(normalizedText, "pending review")
            || TextNormalizer.ContainsPhrase(normalizedText, "review pending")
            || TextNormalizer.ContainsPhrase(normalizedText, "needs review")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting on qa")
            || TextNormalizer.ContainsPhrase(normalizedText, "human approval")
            || TextNormalizer.ContainsPhrase(normalizedText, "human escalation")
            || TextNormalizer.ContainsPhrase(normalizedText, "manual rerun")
            || TextNormalizer.ContainsPhrase(normalizedText, "branch outcome confirmation");
    }
}

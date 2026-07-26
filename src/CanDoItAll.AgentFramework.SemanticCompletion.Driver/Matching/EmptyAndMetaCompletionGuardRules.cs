using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class EmptyTextGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        return string.IsNullOrWhiteSpace(normalizedText)
            ? new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Unknown,
                "empty",
                "empty_text")
            : null;
    }
}

internal sealed class MetaCompletionTermGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        var containsMetaTerm =
            TextNormalizer.ContainsPhrase(normalizedText, "complete reference list")
            || TextNormalizer.ContainsPhrase(normalizedText, "done is a word")
            || TextNormalizer.ContainsPhrase(normalizedText, "word in the glossary")
            || TextNormalizer.ContainsPhrase(normalizedText, "completed status option")
            || TextNormalizer.ContainsPhrase(normalizedText, "status option")
            || TextNormalizer.ContainsPhrase(normalizedText, "enum includes completed")
            || TextNormalizer.ContainsPhrase(normalizedText, "status enum")
            || TextNormalizer.ContainsPhrase(normalizedText, "prior run")
            || TextNormalizer.ContainsPhrase(normalizedText, "previous run")
            || TextNormalizer.ContainsPhrase(normalizedText, "previous step")
            || TextNormalizer.ContainsPhrase(normalizedText, "no status");

        return containsMetaTerm
            ? new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Unknown,
                "meta_completion_term",
                "meta_completion_term")
            : null;
    }
}

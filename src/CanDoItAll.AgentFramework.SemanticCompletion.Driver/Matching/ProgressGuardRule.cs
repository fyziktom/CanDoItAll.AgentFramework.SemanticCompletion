using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class ProgressGuardRule : IAgentSemanticCompletionGuardRule
{
    public AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy)
    {
        var hasConfiguredNegation = policy.TryFindCompletionNegation(
            normalizedText,
            out var configuredNegation);
        var hasNegationPattern = ContainsCompletionNegationPattern(
            normalizedText,
            out var negationPattern);
        if (!ContainsInProgressPattern(normalizedText)
            && !hasConfiguredNegation
            && !hasNegationPattern)
        {
            return null;
        }

        return new AgentSemanticCompletionGuardHit(
            AgentSemanticCompletionStatus.InProgress,
            "completion_negation_or_progress",
            configuredNegation ?? negationPattern ?? "progress_pattern");
    }

    private static bool ContainsInProgressPattern(string normalizedText)
    {
        return TextNormalizer.ContainsPhrase(normalizedText, "in progress")
            || TextNormalizer.ContainsPhrase(normalizedText, "still working")
            || TextNormalizer.ContainsPhrase(normalizedText, "ongoing")
            || TextNormalizer.ContainsPhrase(normalizedText, "still running")
            || TextNormalizer.ContainsPhrase(normalizedText, "started")
            || TextNormalizer.ContainsPhrase(normalizedText, "preparing")
            || TextNormalizer.ContainsPhrase(normalizedText, "halfway")
            || TextNormalizer.ContainsPhrase(normalizedText, "not yet")
            || TextNormalizer.ContainsPhrase(normalizedText, "not done yet")
            || TextNormalizer.ContainsPhrase(normalizedText, "still needs")
            || TextNormalizer.ContainsPhrase(normalizedText, "not submitted yet")
            || TextNormalizer.ContainsPhrase(normalizedText, "not been submitted yet")
            || TextNormalizer.ContainsPhrase(normalizedText, "finalizer has not")
            || TextNormalizer.ContainsPhrase(normalizedText, "waiting on tool")
            || TextNormalizer.ContainsPhrase(normalizedText, "retry scheduled")
            || TextNormalizer.ContainsPhrase(normalizedText, "provider fallback retry")
            || TextNormalizer.ContainsPhrase(normalizedText, "proofs are still running")
            || TextNormalizer.ContainsPhrase(normalizedText, "proofs to rerun")
            || TextNormalizer.ContainsPhrase(normalizedText, "format repair")
            || TextNormalizer.ContainsPhrase(normalizedText, "fresh step retry")
            || TextNormalizer.ContainsPhrase(normalizedText, "process launch provisioning")
            || TextNormalizer.ContainsPhrase(normalizedText, "later today")
            || TextNormalizer.ContainsPhrase(normalizedText, "finish later")
            || TextNormalizer.ContainsPhrase(normalizedText, "finished later")
            || TextNormalizer.ContainsPhrase(normalizedText, "finish tomorrow")
            || TextNormalizer.ContainsPhrase(normalizedText, "will finish")
            || TextNormalizer.ContainsPhrase(normalizedText, "almost complete")
            || TextNormalizer.ContainsPhrase(normalizedText, "partially complete")
            || TextNormalizer.ContainsPhrase(normalizedText, "unfinished");
    }

    private static bool ContainsCompletionNegationPattern(
        string normalizedText,
        out string? matchedPhrase)
    {
        matchedPhrase = null;

        if (TextNormalizer.ContainsPhrase(normalizedText, "incomplete")
            || TextNormalizer.ContainsPhrase(normalizedText, "unfinished"))
        {
            matchedPhrase = "incomplete_or_unfinished";
            return true;
        }

        var tokens = TextNormalizer.TokenizeNormalized(normalizedText);
        for (var index = 0; index < tokens.Count; index++)
        {
            if (!IsCompletionToken(tokens[index]))
            {
                continue;
            }

            var start = Math.Max(0, index - 5);
            for (var lookback = index - 1; lookback >= start; lookback--)
            {
                if (!IsNegationToken(tokens[lookback]))
                {
                    continue;
                }

                matchedPhrase = string.Join(" ", tokens.Skip(lookback).Take(index - lookback + 1));
                return true;
            }
        }

        return false;
    }

    private static bool IsCompletionToken(string token)
        => token is "complete"
            or "completed"
            or "completing"
            or "completion"
            or "done"
            or "finish"
            or "finished"
            or "finishing"
            or "implemented"
            or "validated"
            or "resolved"
            or "closed"
            or "delivered"
            or "finalized";

    private static bool IsNegationToken(string token)
        => token is "not"
            or "no"
            or "never"
            or "cannot"
            or "can't"
            or "cant"
            or "couldn't"
            or "couldnt"
            or "won't"
            or "wont"
            or "unable";
}

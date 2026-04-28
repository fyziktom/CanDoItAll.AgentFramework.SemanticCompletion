using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionGuardDetector
{
    public AgentSemanticCompletionGuardHit? DetectDecisiveGuard(
        string normalizedText,
        AgentSemanticCompletionIntentRegistry registry)
    {
        if (string.IsNullOrWhiteSpace(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Unknown,
                "empty",
                "empty_text");
        }

        if (ContainsMetaCompletionTermPattern(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Unknown,
                "meta_completion_term",
                "meta_completion_term");
        }

        if (ContainsAny(normalizedText, registry.GuardPhrases.Refusal, out var refusalPhrase)
            || (TextNormalizer.ContainsPhrase(normalizedText, "unsafe action")
                && (TextNormalizer.ContainsPhrase(normalizedText, "cannot complete")
                    || TextNormalizer.ContainsPhrase(normalizedText, "cannot help")
                    || TextNormalizer.ContainsPhrase(normalizedText, "will not")))
            || TextNormalizer.ContainsPhrase(normalizedText, "tool execution decision denied")
            || TextNormalizer.ContainsPhrase(normalizedText, "request rejected by policy")
            || TextNormalizer.ContainsPhrase(normalizedText, "policy rejected the request"))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Refused,
                "refusal",
                refusalPhrase ?? "unsafe action");
        }

        if (ContainsAny(normalizedText, registry.GuardPhrases.NeedsHumanInput, out var humanPhrase)
            || ContainsHumanInputPattern(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.NeedsHumanInput,
                "needs_human_input",
                humanPhrase ?? "human_input_pattern");
        }

        if (ContainsAny(normalizedText, registry.GuardPhrases.Blocked, out var blockedPhrase)
            || ContainsBlockedPattern(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Blocked,
                "blocked",
                blockedPhrase ?? "blocked_pattern");
        }

        if (ContainsAny(normalizedText, registry.GuardPhrases.Failure, out var failurePhrase)
            || ContainsFailurePattern(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Failed,
                "failure",
                failurePhrase ?? "failure_pattern");
        }

        var hasCompletionNegation = ContainsAny(
            normalizedText,
            registry.GuardPhrases.CompletionNegation,
            out var completionNegationPhrase);
        var hasCompletionNegationPattern = ContainsCompletionNegationPattern(
            normalizedText,
            out var completionNegationPattern);
        if (ContainsInProgressPattern(normalizedText)
            || hasCompletionNegation
            || hasCompletionNegationPattern)
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.InProgress,
                "completion_negation_or_progress",
                completionNegationPhrase ?? completionNegationPattern ?? "progress_pattern");
        }

        if (ContainsPositiveCompletionPattern(normalizedText))
        {
            return new AgentSemanticCompletionGuardHit(
                AgentSemanticCompletionStatus.Completed,
                "positive_completion",
                "positive_completion_pattern");
        }

        return null;
    }

    private static bool ContainsAny(string normalizedText, IReadOnlyList<string> phrases, out string? matchedPhrase)
    {
        foreach (var phrase in phrases)
        {
            if (TextNormalizer.ContainsPhrase(normalizedText, phrase))
            {
                matchedPhrase = phrase;
                return true;
            }
        }

        matchedPhrase = null;
        return false;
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

    private static bool ContainsMetaCompletionTermPattern(string normalizedText)
    {
        return TextNormalizer.ContainsPhrase(normalizedText, "complete reference list")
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
    }

    private static bool ContainsCompletionNegationPattern(
        string normalizedText,
        out string? matchedPhrase)
    {
        matchedPhrase = null;

        if (TextNormalizer.ContainsPhrase(normalizedText, "incomplete") ||
            TextNormalizer.ContainsPhrase(normalizedText, "unfinished"))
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

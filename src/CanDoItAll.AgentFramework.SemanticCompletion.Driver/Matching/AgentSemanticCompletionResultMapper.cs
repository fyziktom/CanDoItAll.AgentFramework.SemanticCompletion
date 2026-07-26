using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal static class AgentSemanticCompletionResultMapper
{
    public static AgentSemanticCompletionResult Map(
        SemanticClassificationResult<AgentSemanticCompletionStatus> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new AgentSemanticCompletionResult(
            result.Label ?? AgentSemanticCompletionStatus.Unknown,
            result.Decision switch
            {
                SemanticClassificationDecision.Accepted => AgentSemanticCompletionDecision.Accepted,
                SemanticClassificationDecision.WeakMatch => AgentSemanticCompletionDecision.WeakMatch,
                _ => AgentSemanticCompletionDecision.Rejected,
            },
            result.Score,
            result.Margin,
            result.MatchedIntentKey,
            result.MatchedPhrase,
            result.Matches
                .Select(static match => new AgentSemanticCompletionMatch(
                    match.Label,
                    match.IntentKey,
                    match.Phrase,
                    match.Score))
                .ToArray(),
            result.GuardHits.ToArray());
    }

    public static AgentSemanticCompletionResult CreateDecisive(
        AgentSemanticCompletionStatus status,
        string matchedIntentKey,
        string matchedPhrase,
        string guardHit)
    {
        return new AgentSemanticCompletionResult(
            status,
            AgentSemanticCompletionDecision.Accepted,
            1,
            1,
            matchedIntentKey,
            matchedPhrase,
            Array.Empty<AgentSemanticCompletionMatch>(),
            [guardHit]);
    }
}

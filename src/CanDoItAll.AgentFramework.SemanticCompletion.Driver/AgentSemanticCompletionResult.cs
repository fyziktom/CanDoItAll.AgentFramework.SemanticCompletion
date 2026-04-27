namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public sealed record AgentSemanticCompletionResult(
    AgentSemanticCompletionStatus Status,
    AgentSemanticCompletionDecision Decision,
    float Score,
    float Margin,
    string MatchedIntentKey,
    string MatchedPhrase,
    IReadOnlyList<AgentSemanticCompletionMatch> Matches,
    IReadOnlyList<string> GuardHits)
{
    public static AgentSemanticCompletionResult Unknown(
        IReadOnlyList<AgentSemanticCompletionMatch>? matches = null,
        IReadOnlyList<string>? guardHits = null)
    {
        return new AgentSemanticCompletionResult(
            AgentSemanticCompletionStatus.Unknown,
            AgentSemanticCompletionDecision.Rejected,
            0,
            0,
            string.Empty,
            string.Empty,
            matches ?? Array.Empty<AgentSemanticCompletionMatch>(),
            guardHits ?? Array.Empty<string>());
    }
}

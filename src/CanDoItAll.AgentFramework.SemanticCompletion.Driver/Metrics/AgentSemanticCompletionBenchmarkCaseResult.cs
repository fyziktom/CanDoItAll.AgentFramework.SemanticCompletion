namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed record AgentSemanticCompletionBenchmarkCaseResult(
    string CaseId,
    AgentSemanticCompletionStatus ExpectedStatus,
    AgentSemanticCompletionStatus ActualStatus,
    AgentSemanticCompletionDecision Decision,
    bool IsHardNegative,
    string Group,
    string Text,
    float Score,
    float Margin,
    string MatchedIntentKey,
    string MatchedPhrase,
    IReadOnlyList<string> GuardHits)
{
    public bool IsCorrect => ExpectedStatus == ActualStatus;
}

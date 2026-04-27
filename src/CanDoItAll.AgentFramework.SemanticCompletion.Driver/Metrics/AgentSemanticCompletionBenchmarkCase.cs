namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed class AgentSemanticCompletionBenchmarkCase
{
    public string CaseId { get; init; } = string.Empty;

    public AgentSemanticCompletionStatus ExpectedStatus { get; init; }

    public string Group { get; init; } = string.Empty;

    public bool IsHardNegative { get; init; }

    public string Text { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}

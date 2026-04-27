namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed class ConfusionMatrix
{
    private readonly Dictionary<(AgentSemanticCompletionStatus Expected, AgentSemanticCompletionStatus Actual), int> _counts = [];

    public IReadOnlyDictionary<string, int> Counts => _counts.ToDictionary(
        pair => $"{pair.Key.Expected}->{pair.Key.Actual}",
        pair => pair.Value,
        StringComparer.Ordinal);

    public void Add(AgentSemanticCompletionStatus expected, AgentSemanticCompletionStatus actual)
    {
        var key = (expected, actual);
        _counts[key] = _counts.GetValueOrDefault(key) + 1;
    }

    public int Get(AgentSemanticCompletionStatus expected, AgentSemanticCompletionStatus actual)
    {
        return _counts.GetValueOrDefault((expected, actual));
    }

    public AgentSemanticCompletionStatusMetrics GetMetrics(AgentSemanticCompletionStatus status)
    {
        var truePositive = Get(status, status);
        var falsePositive = Enum.GetValues<AgentSemanticCompletionStatus>()
            .Where(expected => expected != status)
            .Sum(expected => Get(expected, status));
        var falseNegative = Enum.GetValues<AgentSemanticCompletionStatus>()
            .Where(actual => actual != status)
            .Sum(actual => Get(status, actual));

        return new AgentSemanticCompletionStatusMetrics(status, truePositive, falsePositive, falseNegative);
    }
}

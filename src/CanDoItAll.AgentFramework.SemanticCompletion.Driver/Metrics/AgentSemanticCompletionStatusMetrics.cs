namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed record AgentSemanticCompletionStatusMetrics(
    AgentSemanticCompletionStatus Status,
    int TruePositive,
    int FalsePositive,
    int FalseNegative)
{
    public double Precision => TruePositive + FalsePositive == 0
        ? 0
        : (double)TruePositive / (TruePositive + FalsePositive);

    public double Recall => TruePositive + FalseNegative == 0
        ? 0
        : (double)TruePositive / (TruePositive + FalseNegative);

    public double F1 => Precision + Recall == 0
        ? 0
        : 2 * Precision * Recall / (Precision + Recall);
}

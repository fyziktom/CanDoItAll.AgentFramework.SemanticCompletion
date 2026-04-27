namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed class AgentSemanticCompletionBenchmarkThresholds
{
    public int SchemaVersion { get; init; } = 1;

    public double MinimumAccuracy { get; init; } = 0.8;

    public double MinimumMacroPrecision { get; init; } = 0.78;

    public double MinimumMacroRecall { get; init; } = 0.78;

    public double MinimumMacroF1 { get; init; } = 0.8;

    public double MinimumCompletedPrecision { get; init; } = 0.9;

    public double MinimumCompletedRecall { get; init; } = 0.8;

    public int MaximumHardNegativeFalseCompleted { get; init; } = 0;

    public string Notes { get; init; } = string.Empty;
}

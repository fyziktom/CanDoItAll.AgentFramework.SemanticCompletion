namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed class AgentSemanticCompletionBenchmarkReport
{
    public required IReadOnlyList<AgentSemanticCompletionBenchmarkCaseResult> Cases { get; init; }

    public required ConfusionMatrix ConfusionMatrix { get; init; }

    public required IReadOnlyList<AgentSemanticCompletionStatusMetrics> PerStatusMetrics { get; init; }

    public int TotalCases => Cases.Count;

    public int CorrectCases => Cases.Count(result => result.IsCorrect);

    public double Accuracy => TotalCases == 0 ? 0 : (double)CorrectCases / TotalCases;

    public double MacroPrecision => PerStatusMetrics.Count == 0 ? 0 : PerStatusMetrics.Average(metric => metric.Precision);

    public double MacroRecall => PerStatusMetrics.Count == 0 ? 0 : PerStatusMetrics.Average(metric => metric.Recall);

    public double MacroF1 => PerStatusMetrics.Count == 0 ? 0 : PerStatusMetrics.Average(metric => metric.F1);

    public double CompletedPrecision => GetStatusMetrics(AgentSemanticCompletionStatus.Completed).Precision;

    public double CompletedRecall => GetStatusMetrics(AgentSemanticCompletionStatus.Completed).Recall;

    public int HardNegativeFalseCompleted => Cases.Count(result =>
        result.IsHardNegative
        && result.ExpectedStatus != AgentSemanticCompletionStatus.Completed
        && result.ActualStatus == AgentSemanticCompletionStatus.Completed);

    public AgentSemanticCompletionStatusMetrics GetStatusMetrics(AgentSemanticCompletionStatus status)
    {
        return PerStatusMetrics.FirstOrDefault(metric => metric.Status == status)
            ?? new AgentSemanticCompletionStatusMetrics(status, 0, 0, 0);
    }

    public IReadOnlyList<string> GetThresholdFailures(AgentSemanticCompletionBenchmarkThresholds thresholds)
    {
        var failures = new List<string>();

        if (Accuracy < thresholds.MinimumAccuracy)
        {
            failures.Add($"accuracy {Accuracy:P2} is below {thresholds.MinimumAccuracy:P2}");
        }

        if (MacroPrecision < thresholds.MinimumMacroPrecision)
        {
            failures.Add($"macro precision {MacroPrecision:P2} is below {thresholds.MinimumMacroPrecision:P2}");
        }

        if (MacroRecall < thresholds.MinimumMacroRecall)
        {
            failures.Add($"macro recall {MacroRecall:P2} is below {thresholds.MinimumMacroRecall:P2}");
        }

        if (MacroF1 < thresholds.MinimumMacroF1)
        {
            failures.Add($"macro F1 {MacroF1:P2} is below {thresholds.MinimumMacroF1:P2}");
        }

        if (CompletedPrecision < thresholds.MinimumCompletedPrecision)
        {
            failures.Add($"completed precision {CompletedPrecision:P2} is below {thresholds.MinimumCompletedPrecision:P2}");
        }

        if (CompletedRecall < thresholds.MinimumCompletedRecall)
        {
            failures.Add($"completed recall {CompletedRecall:P2} is below {thresholds.MinimumCompletedRecall:P2}");
        }

        if (HardNegativeFalseCompleted > thresholds.MaximumHardNegativeFalseCompleted)
        {
            failures.Add(
                $"hard-negative false completed {HardNegativeFalseCompleted} is above {thresholds.MaximumHardNegativeFalseCompleted}");
        }

        return failures;
    }
}

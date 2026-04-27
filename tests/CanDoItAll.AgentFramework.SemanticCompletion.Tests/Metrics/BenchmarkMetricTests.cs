using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Metrics;

public sealed class BenchmarkMetricTests
{
    [Fact]
    public void Report_ComputesMacroMetricsAndThresholdFailures()
    {
        var confusionMatrix = new ConfusionMatrix();
        confusionMatrix.Add(AgentSemanticCompletionStatus.Completed, AgentSemanticCompletionStatus.Completed);
        confusionMatrix.Add(AgentSemanticCompletionStatus.Completed, AgentSemanticCompletionStatus.Failed);
        confusionMatrix.Add(AgentSemanticCompletionStatus.Failed, AgentSemanticCompletionStatus.Failed);

        var report = new AgentSemanticCompletionBenchmarkReport
        {
            Cases =
            [
                CreateCase("C1", AgentSemanticCompletionStatus.Completed, AgentSemanticCompletionStatus.Completed),
                CreateCase("C2", AgentSemanticCompletionStatus.Completed, AgentSemanticCompletionStatus.Failed, isHardNegative: true),
                CreateCase("F1", AgentSemanticCompletionStatus.Failed, AgentSemanticCompletionStatus.Failed),
            ],
            ConfusionMatrix = confusionMatrix,
            PerStatusMetrics = Enum.GetValues<AgentSemanticCompletionStatus>()
                .Select(confusionMatrix.GetMetrics)
                .ToArray(),
        };

        Assert.Equal(2.0 / 3.0, report.Accuracy, precision: 6);
        Assert.Equal(1.0, report.CompletedPrecision, precision: 6);
        Assert.Equal(0.5, report.CompletedRecall, precision: 6);
        Assert.Empty(report.GetThresholdFailures(new AgentSemanticCompletionBenchmarkThresholds
        {
            MinimumAccuracy = 0.5,
            MinimumMacroPrecision = 0,
            MinimumMacroRecall = 0,
            MinimumMacroF1 = 0,
            MinimumCompletedPrecision = 0.9,
            MinimumCompletedRecall = 0.5,
            MaximumHardNegativeFalseCompleted = 0,
        }));
    }

    private static AgentSemanticCompletionBenchmarkCaseResult CreateCase(
        string caseId,
        AgentSemanticCompletionStatus expected,
        AgentSemanticCompletionStatus actual,
        bool isHardNegative = false)
    {
        return new AgentSemanticCompletionBenchmarkCaseResult(
            caseId,
            expected,
            actual,
            AgentSemanticCompletionDecision.Accepted,
            isHardNegative,
            "test",
            "test text",
            1,
            1,
            "test",
            "test",
            Array.Empty<string>());
    }
}

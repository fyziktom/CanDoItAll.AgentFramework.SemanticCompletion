using System.Text.Json;
using System.Text.Json.Serialization;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

public sealed class AgentSemanticCompletionBenchmarkRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter(),
        },
    };

    private readonly IAgentSemanticCompletionDriver _driver;

    public AgentSemanticCompletionBenchmarkRunner(IAgentSemanticCompletionDriver driver)
    {
        _driver = driver;
    }

    public async ValueTask<AgentSemanticCompletionBenchmarkReport> RunAsync(
        IReadOnlyList<AgentSemanticCompletionBenchmarkCase> cases,
        CancellationToken cancellationToken = default)
    {
        var results = new List<AgentSemanticCompletionBenchmarkCaseResult>(cases.Count);
        var confusionMatrix = new ConfusionMatrix();

        foreach (var benchmarkCase in cases)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var classification = await _driver.ClassifyAsync(
                new AgentSemanticCompletionRequest(benchmarkCase.Text),
                cancellationToken);

            var result = new AgentSemanticCompletionBenchmarkCaseResult(
                benchmarkCase.CaseId,
                benchmarkCase.ExpectedStatus,
                classification.Status,
                classification.Decision,
                benchmarkCase.IsHardNegative,
                benchmarkCase.Group,
                benchmarkCase.Text,
                classification.Score,
                classification.Margin,
                classification.MatchedIntentKey,
                classification.MatchedPhrase,
                classification.GuardHits);

            results.Add(result);
            confusionMatrix.Add(result.ExpectedStatus, result.ActualStatus);
        }

        var perStatus = Enum.GetValues<AgentSemanticCompletionStatus>()
            .Select(confusionMatrix.GetMetrics)
            .ToArray();

        return new AgentSemanticCompletionBenchmarkReport
        {
            Cases = results,
            ConfusionMatrix = confusionMatrix,
            PerStatusMetrics = perStatus,
        };
    }

    public static async ValueTask<IReadOnlyList<AgentSemanticCompletionBenchmarkCase>> LoadCasesAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Benchmark dataset file was not found: {path}", path);
        }

        var cases = new List<AgentSemanticCompletionBenchmarkCase>();
        var lineNumber = 0;

        await foreach (var line in File.ReadLinesAsync(path, cancellationToken))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var benchmarkCase = JsonSerializer.Deserialize<AgentSemanticCompletionBenchmarkCase>(line, JsonOptions)
                ?? throw new InvalidOperationException($"Benchmark row {lineNumber} in {path} could not be parsed.");

            if (string.IsNullOrWhiteSpace(benchmarkCase.CaseId))
            {
                throw new InvalidOperationException($"Benchmark row {lineNumber} in {path} has an empty caseId.");
            }

            cases.Add(benchmarkCase);
        }

        if (cases.Count == 0)
        {
            throw new InvalidOperationException($"Benchmark dataset {path} did not contain any cases.");
        }

        return cases;
    }

    public static async ValueTask<AgentSemanticCompletionBenchmarkThresholds> LoadThresholdsAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Benchmark thresholds file was not found: {path}", path);
        }

        await using var stream = File.OpenRead(path);
        var thresholds = await JsonSerializer.DeserializeAsync<AgentSemanticCompletionBenchmarkThresholds>(
            stream,
            JsonOptions,
            cancellationToken);

        return thresholds ?? throw new InvalidOperationException($"Benchmark thresholds file {path} could not be parsed.");
    }
}

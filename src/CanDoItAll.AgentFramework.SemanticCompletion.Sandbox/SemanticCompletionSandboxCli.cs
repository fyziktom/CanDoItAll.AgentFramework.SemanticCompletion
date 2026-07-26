using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;
using CanDoItAll.AgentFramework.SemanticCompletion.Onnx;
using CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox;

internal static class SemanticCompletionSandboxCli
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter(),
        },
    };

    public static bool IsCliCommand(string command)
    {
        return command.Equals("classify", StringComparison.OrdinalIgnoreCase)
            || command.Equals("benchmark", StringComparison.OrdinalIgnoreCase)
            || command.Equals("latency", StringComparison.OrdinalIgnoreCase)
            || command.Equals("download-model", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            return args[0].ToLowerInvariant() switch
            {
                "classify" => await RunClassifyAsync(args[1..]),
                "benchmark" => await RunBenchmarkAsync(args[1..]),
                "latency" => await RunLatencyAsync(args[1..]),
                "download-model" => await RunDownloadModelAsync(args[1..]),
                _ => PrintUnknownCommand(args[0]),
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static async Task<int> RunClassifyAsync(string[] args)
    {
        var options = ParseOptions(args);
        var text = GetRequiredOption(options, "text");
        var intentPath = GetOption(options, "intents") ?? SemanticCompletionSandboxPaths.DefaultIntentPath;
        var modelDirectory = GetOption(options, "model-dir") ?? SemanticCompletionSandboxPaths.DefaultModelDirectory;
        var embeddingMode = ParseEmbeddingMode(GetOption(options, "embedding"));
        var service = CreateService();

        var result = await service.ClassifyAsync(text, intentPath, modelDirectory, embeddingMode);

        Console.WriteLine($"Status: {result.Result.Status}");
        Console.WriteLine($"Decision: {result.Result.Decision}");
        Console.WriteLine($"Embedding provider: {result.Provider.ProviderName}");
        Console.WriteLine($"Model directory: {result.Provider.ModelDirectory}");
        Console.WriteLine($"Score: {result.Result.Score:F4}");
        Console.WriteLine($"Margin: {result.Result.Margin:F4}");
        Console.WriteLine($"Matched intent: {result.Result.MatchedIntentKey}");
        Console.WriteLine($"Matched phrase: {result.Result.MatchedPhrase}");
        Console.WriteLine($"Guard hits: {(result.Result.GuardHits.Count == 0 ? "none" : string.Join(", ", result.Result.GuardHits))}");

        return 0;
    }

    private static async Task<int> RunBenchmarkAsync(string[] args)
    {
        var options = ParseOptions(args);
        var datasetPath = GetRequiredOption(options, "dataset");
        var intentPath = GetOption(options, "intents") ?? SemanticCompletionSandboxPaths.DefaultIntentPath;
        var thresholdPath = GetOption(options, "thresholds") ?? SemanticCompletionSandboxPaths.DefaultThresholdPath;
        var jsonOutputPath = GetOption(options, "json-output");
        var markdownOutputPath = GetOption(options, "markdown-output");
        var modelDirectory = GetOption(options, "model-dir") ?? SemanticCompletionSandboxPaths.DefaultModelDirectory;
        var embeddingMode = ParseEmbeddingMode(GetOption(options, "embedding"));
        var service = CreateService();

        var result = await service.RunBenchmarkAsync(datasetPath, intentPath, thresholdPath, modelDirectory, embeddingMode);

        PrintBenchmarkReport(result.Report, result.Failures, result.Provider);

        if (!string.IsNullOrWhiteSpace(jsonOutputPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(jsonOutputPath))!);
            await File.WriteAllTextAsync(jsonOutputPath, JsonSerializer.Serialize(result.Report, JsonOptions));
        }

        if (!string.IsNullOrWhiteSpace(markdownOutputPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(markdownOutputPath))!);
            await File.WriteAllTextAsync(markdownOutputPath, CreateMarkdownReport(result.Report, result.Failures, result.Provider));
        }

        return result.Failures.Count == 0 ? 0 : 1;
    }

    private static async Task<int> RunLatencyAsync(string[] args)
    {
        var options = ParseOptions(args);
        var text = GetOption(options, "text") ?? "All requested checks are green and the report has been produced.";
        var intentPath = GetOption(options, "intents") ?? SemanticCompletionSandboxPaths.DefaultIntentPath;
        var modelDirectory = GetOption(options, "model-dir") ?? SemanticCompletionSandboxPaths.DefaultModelDirectory;
        var embeddingMode = ParseEmbeddingMode(GetOption(options, "embedding"));
        var iterations = ParsePositiveIntOption(options, "iterations", 25);
        var warmup = ParseNonNegativeIntOption(options, "warmup", 3);
        var service = CreateService();

        var initialStopwatch = Stopwatch.StartNew();
        var initial = await service.ClassifyAsync(text, intentPath, modelDirectory, embeddingMode);
        initialStopwatch.Stop();

        for (var index = 0; index < warmup; index++)
        {
            await service.ClassifyAsync(text, intentPath, modelDirectory, embeddingMode);
        }

        var timings = new double[iterations];
        SandboxClassificationResult? last = null;
        for (var index = 0; index < iterations; index++)
        {
            var stopwatch = Stopwatch.StartNew();
            last = await service.ClassifyAsync(text, intentPath, modelDirectory, embeddingMode);
            stopwatch.Stop();
            timings[index] = stopwatch.Elapsed.TotalMilliseconds;
        }

        Array.Sort(timings);
        var average = timings.Average();
        var p50 = Percentile(timings, 0.50);
        var p95 = Percentile(timings, 0.95);

        Console.WriteLine($"Embedding provider: {initial.Provider.ProviderName}");
        Console.WriteLine($"Model directory: {initial.Provider.ModelDirectory}");
        Console.WriteLine($"Initial classify including driver build: {initialStopwatch.Elapsed.TotalMilliseconds:N0} ms");
        Console.WriteLine($"Warmup iterations: {warmup}");
        Console.WriteLine($"Measured iterations: {iterations}");
        Console.WriteLine($"Warm classify min: {timings[0]:N1} ms");
        Console.WriteLine($"Warm classify avg: {average:N1} ms");
        Console.WriteLine($"Warm classify p50: {p50:N1} ms");
        Console.WriteLine($"Warm classify p95: {p95:N1} ms");
        Console.WriteLine($"Warm classify max: {timings[^1]:N1} ms");
        Console.WriteLine($"Last status: {last?.Result.Status}");
        Console.WriteLine($"Last decision: {last?.Result.Decision}");
        Console.WriteLine($"Last score: {last?.Result.Score:F4}");

        return 0;
    }

    private static async Task<int> RunDownloadModelAsync(string[] args)
    {
        var options = ParseOptions(args);
        var modelDirectory = GetOption(options, "model-dir") ?? SemanticCompletionSandboxPaths.DefaultModelDirectory;
        var repositoryId = GetOption(options, "repository") ?? "Xenova/all-MiniLM-L6-v2";
        var service = CreateService();
        var files = await service.DownloadModelAsync(new HuggingFaceModelDownloadOptions
        {
            RepositoryId = repositoryId,
            OutputDirectory = modelDirectory,
        });

        Console.WriteLine($"Downloaded or verified {files.Count} files for {repositoryId}.");
        foreach (var file in files)
        {
            Console.WriteLine(file);
        }

        return 0;
    }

    private static SemanticCompletionSandboxService CreateService()
    {
        return new SemanticCompletionSandboxService(new HttpClient());
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (!name.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unexpected argument '{name}'. Options must use --name value syntax.");
            }

            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Option '{name}' requires a value.");
            }

            options[name[2..]] = args[++index];
        }

        return options;
    }

    private static EmbeddingProviderMode ParseEmbeddingMode(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "onnx" => EmbeddingProviderMode.Onnx,
            "local" or "hash" or "hashing" => EmbeddingProviderMode.LocalHashing,
            _ => EmbeddingProviderMode.Auto,
        };
    }

    private static int ParsePositiveIntOption(
        IReadOnlyDictionary<string, string> options,
        string name,
        int defaultValue)
    {
        var value = ParseNonNegativeIntOption(options, name, defaultValue);
        return value > 0 ? value : throw new ArgumentException($"Option '--{name}' must be greater than zero.");
    }

    private static int ParseNonNegativeIntOption(
        IReadOnlyDictionary<string, string> options,
        string name,
        int defaultValue)
    {
        if (!options.TryGetValue(name, out var rawValue))
        {
            return defaultValue;
        }

        return int.TryParse(rawValue, out var value) && value >= 0
            ? value
            : throw new ArgumentException($"Option '--{name}' must be a non-negative integer.");
    }

    private static double Percentile(double[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
        {
            return 0;
        }

        var index = Math.Ceiling(percentile * sortedValues.Length) - 1;
        return sortedValues[Math.Clamp((int)index, 0, sortedValues.Length - 1)];
    }

    private static string GetRequiredOption(IReadOnlyDictionary<string, string> options, string name)
    {
        return GetOption(options, name)
            ?? throw new ArgumentException($"Missing required option '--{name}'.");
    }

    private static string? GetOption(IReadOnlyDictionary<string, string> options, string name)
    {
        return options.TryGetValue(name, out var value) ? value : null;
    }

    private static void PrintBenchmarkReport(
        AgentSemanticCompletionBenchmarkReport report,
        IReadOnlyList<string> failures,
        EmbeddingProviderInfo provider)
    {
        Console.WriteLine($"Embedding provider: {provider.ProviderName}");
        Console.WriteLine($"Model directory: {provider.ModelDirectory}");
        Console.WriteLine($"Total cases: {report.TotalCases}");
        Console.WriteLine($"Accuracy: {report.Accuracy:P2}");
        Console.WriteLine($"Macro precision: {report.MacroPrecision:P2}");
        Console.WriteLine($"Macro recall: {report.MacroRecall:P2}");
        Console.WriteLine($"Macro F1: {report.MacroF1:P2}");
        Console.WriteLine($"Completed precision: {report.CompletedPrecision:P2}");
        Console.WriteLine($"Completed recall: {report.CompletedRecall:P2}");
        Console.WriteLine($"Hard-negative false completed: {report.HardNegativeFalseCompleted}");
        Console.WriteLine();
        Console.WriteLine("Per-status metrics:");

        foreach (var metric in report.PerStatusMetrics)
        {
            Console.WriteLine(
                $"- {metric.Status}: precision {metric.Precision:P2}, recall {metric.Recall:P2}, F1 {metric.F1:P2}");
        }

        Console.WriteLine();
        Console.WriteLine("Confusion matrix:");
        foreach (var count in report.ConfusionMatrix.Counts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"- {count.Key}: {count.Value}");
        }

        Console.WriteLine();
        Console.WriteLine(failures.Count == 0 ? "Benchmark gates: passed" : "Benchmark gates: failed");
        foreach (var failure in failures)
        {
            Console.WriteLine($"- {failure}");
        }
    }

    private static string CreateMarkdownReport(
        AgentSemanticCompletionBenchmarkReport report,
        IReadOnlyList<string> failures,
        EmbeddingProviderInfo provider)
    {
        var lines = new List<string>
        {
            "# Agent Semantic Completion Benchmark",
            string.Empty,
            $"Embedding provider: `{provider.ProviderName}`",
            $"Model directory: `{provider.ModelDirectory}`",
            string.Empty,
            "| Metric | Value |",
            "|---|---:|",
            $"| Total cases | {report.TotalCases} |",
            $"| Accuracy | {report.Accuracy:P2} |",
            $"| Macro precision | {report.MacroPrecision:P2} |",
            $"| Macro recall | {report.MacroRecall:P2} |",
            $"| Macro F1 | {report.MacroF1:P2} |",
            $"| Completed precision | {report.CompletedPrecision:P2} |",
            $"| Completed recall | {report.CompletedRecall:P2} |",
            $"| Hard-negative false completed | {report.HardNegativeFalseCompleted} |",
            string.Empty,
            failures.Count == 0 ? "Benchmark gates: passed" : "Benchmark gates: failed",
        };

        lines.AddRange(failures.Select(failure => $"- {failure}"));
        lines.Add(string.Empty);
        lines.Add("## Per-Status Metrics");
        lines.Add(string.Empty);
        lines.Add("| Status | Precision | Recall | F1 |");
        lines.Add("|---|---:|---:|---:|");
        lines.AddRange(report.PerStatusMetrics.Select(metric =>
            $"| {metric.Status} | {metric.Precision:P2} | {metric.Recall:P2} | {metric.F1:P2} |"));

        return string.Join(Environment.NewLine, lines);
    }

    private static int PrintUnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command '{command}'.");
        return 1;
    }
}

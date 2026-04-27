using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;

public sealed class SemanticCompletionSandboxService
{
    private readonly HttpClient _httpClient;

    public SemanticCompletionSandboxService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async ValueTask<SandboxClassificationResult> ClassifyAsync(
        string text,
        string intentPath,
        string modelDirectory,
        EmbeddingProviderMode mode,
        CancellationToken cancellationToken = default)
    {
        var (driver, providerInfo) = await CreateDriverAsync(intentPath, modelDirectory, mode, cancellationToken);
        var result = await driver.ClassifyAsync(new AgentSemanticCompletionRequest(text), cancellationToken);
        DisposeIfNeeded(driver);
        return new SandboxClassificationResult(result, providerInfo);
    }

    public async ValueTask<SandboxBenchmarkResult> RunBenchmarkAsync(
        string datasetPath,
        string intentPath,
        string thresholdPath,
        string modelDirectory,
        EmbeddingProviderMode mode,
        CancellationToken cancellationToken = default)
    {
        var datasetFullPath = SemanticCompletionSandboxPaths.ResolveExistingFile(datasetPath);
        var thresholdFullPath = SemanticCompletionSandboxPaths.ResolveExistingFile(thresholdPath);
        var (driver, providerInfo) = await CreateDriverAsync(intentPath, modelDirectory, mode, cancellationToken);
        var runner = new AgentSemanticCompletionBenchmarkRunner(driver);
        var cases = await AgentSemanticCompletionBenchmarkRunner.LoadCasesAsync(datasetFullPath, cancellationToken);
        var thresholds = await AgentSemanticCompletionBenchmarkRunner.LoadThresholdsAsync(thresholdFullPath, cancellationToken);
        var report = await runner.RunAsync(cases, cancellationToken);
        DisposeIfNeeded(driver);
        return new SandboxBenchmarkResult(report, report.GetThresholdFailures(thresholds), providerInfo);
    }

    public async ValueTask<IReadOnlyList<string>> DownloadModelAsync(
        HuggingFaceModelDownloadOptions options,
        CancellationToken cancellationToken = default)
    {
        var token = Environment.GetEnvironmentVariable("HF_TOKEN")
            ?? Environment.GetEnvironmentVariable("HUGGINGFACE_TOKEN")
            ?? Environment.GetEnvironmentVariable("HUGGING_FACE_HUB_TOKEN");
        return await new HuggingFaceModelDownloader(_httpClient).DownloadAsync(options, token, cancellationToken);
    }

    public EmbeddingProviderInfo GetProviderInfo(string modelDirectory, EmbeddingProviderMode mode)
    {
        var resolvedModelDirectory = SemanticCompletionSandboxPaths.ResolveDirectory(modelDirectory);
        var options = new OnnxAgentTextEmbeddingOptions
        {
            ModelDirectory = resolvedModelDirectory,
        };
        var onnxAvailable = File.Exists(options.ModelPath) && File.Exists(options.VocabularyPath);

        return mode switch
        {
            EmbeddingProviderMode.LocalHashing => new EmbeddingProviderInfo("local-hashing-v1", resolvedModelDirectory, onnxAvailable, "Local hashing explicitly selected."),
            EmbeddingProviderMode.Onnx when onnxAvailable => new EmbeddingProviderInfo("onnx:Xenova/all-MiniLM-L12-v2", resolvedModelDirectory, true, null),
            EmbeddingProviderMode.Onnx => new EmbeddingProviderInfo("onnx-unavailable", resolvedModelDirectory, false, "ONNX was selected but model.onnx or vocab.txt is missing."),
            _ when onnxAvailable => new EmbeddingProviderInfo("onnx:Xenova/all-MiniLM-L12-v2", resolvedModelDirectory, true, null),
            _ => new EmbeddingProviderInfo("local-hashing-v1", resolvedModelDirectory, false, "ONNX model assets are not present; using deterministic local fallback."),
        };
    }

    private async ValueTask<(IAgentSemanticCompletionDriver Driver, EmbeddingProviderInfo Provider)> CreateDriverAsync(
        string intentPath,
        string modelDirectory,
        EmbeddingProviderMode mode,
        CancellationToken cancellationToken)
    {
        var intentFullPath = SemanticCompletionSandboxPaths.ResolveExistingFile(intentPath);
        var providerInfo = GetProviderInfo(modelDirectory, mode);
        var registry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(intentFullPath, cancellationToken);

        IAgentTextEmbeddingGenerator embeddingGenerator = providerInfo.ProviderName.StartsWith("onnx:", StringComparison.Ordinal)
            ? new OnnxAgentTextEmbeddingGenerator(new OnnxAgentTextEmbeddingOptions
            {
                ModelDirectory = providerInfo.ModelDirectory,
            })
            : new LocalHashingAgentTextEmbeddingGenerator(new LocalHashingAgentTextEmbeddingOptions());

        var classifier = await AgentSemanticCompletionClassifier.CreateAsync(registry, embeddingGenerator, cancellationToken: cancellationToken);
        return (new DisposableSemanticCompletionDriver(classifier, embeddingGenerator), providerInfo);
    }

    private static void DisposeIfNeeded(IAgentSemanticCompletionDriver driver)
    {
        if (driver is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private sealed class DisposableSemanticCompletionDriver : IAgentSemanticCompletionDriver, IDisposable
    {
        private readonly IAgentSemanticCompletionDriver _inner;
        private readonly IAgentTextEmbeddingGenerator _embeddingGenerator;

        public DisposableSemanticCompletionDriver(
            IAgentSemanticCompletionDriver inner,
            IAgentTextEmbeddingGenerator embeddingGenerator)
        {
            _inner = inner;
            _embeddingGenerator = embeddingGenerator;
        }

        public ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
            AgentSemanticCompletionRequest request,
            CancellationToken cancellationToken = default)
        {
            return _inner.ClassifyAsync(request, cancellationToken);
        }

        public void Dispose()
        {
            if (_embeddingGenerator is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}

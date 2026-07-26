using System.Collections.Concurrent;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;
using CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;

public sealed class SemanticCompletionSandboxService : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ConcurrentDictionary<SemanticCompletionDriverCacheKey, Lazy<Task<CachedSemanticCompletionDriver>>> _driverCache = new();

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
        var (driver, providerInfo) = await GetCachedDriverAsync(intentPath, modelDirectory, mode, cancellationToken);
        var result = await driver.ClassifyAsync(new AgentSemanticCompletionRequest(text), cancellationToken);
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
        var (driver, providerInfo) = await GetCachedDriverAsync(intentPath, modelDirectory, mode, cancellationToken);
        var runner = new AgentSemanticCompletionBenchmarkRunner(driver);
        var cases = await AgentSemanticCompletionBenchmarkRunner.LoadCasesAsync(datasetFullPath, cancellationToken);
        var thresholds = await AgentSemanticCompletionBenchmarkRunner.LoadThresholdsAsync(thresholdFullPath, cancellationToken);
        var report = await runner.RunAsync(cases, cancellationToken);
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
            EmbeddingProviderMode.Onnx when onnxAvailable => new EmbeddingProviderInfo(ResolveOnnxProviderName(resolvedModelDirectory), resolvedModelDirectory, true, null),
            EmbeddingProviderMode.Onnx => new EmbeddingProviderInfo("onnx-unavailable", resolvedModelDirectory, false, "ONNX was selected but model.onnx or vocab.txt is missing."),
            _ when onnxAvailable => new EmbeddingProviderInfo(ResolveOnnxProviderName(resolvedModelDirectory), resolvedModelDirectory, true, null),
            _ => new EmbeddingProviderInfo("local-hashing-v1", resolvedModelDirectory, false, "ONNX model assets are not present; using deterministic local fallback."),
        };
    }

    public void Dispose()
    {
        foreach (var lazyDriver in _driverCache.Values)
        {
            if (!lazyDriver.IsValueCreated || !lazyDriver.Value.IsCompletedSuccessfully)
            {
                continue;
            }

            lazyDriver.Value.Result.Dispose();
        }
    }

    private async ValueTask<(IAgentSemanticCompletionDriver Driver, EmbeddingProviderInfo Provider)> GetCachedDriverAsync(
        string intentPath,
        string modelDirectory,
        EmbeddingProviderMode mode,
        CancellationToken cancellationToken)
    {
        var intentReference = ResolveIntentReference(intentPath);
        var providerInfo = GetProviderInfo(modelDirectory, mode);
        var key = new SemanticCompletionDriverCacheKey(intentReference, providerInfo.ProviderName, providerInfo.ModelDirectory);
        var lazyDriver = _driverCache.GetOrAdd(key, _ => new Lazy<Task<CachedSemanticCompletionDriver>>(
            () => CreateCachedDriverAsync(intentReference, providerInfo),
            LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return (await lazyDriver.Value.WaitAsync(cancellationToken), providerInfo);
        }
        catch
        {
            if (lazyDriver.IsValueCreated && lazyDriver.Value.IsFaulted)
            {
                _driverCache.TryRemove(key, out _);
            }

            throw;
        }
    }

    private static async Task<CachedSemanticCompletionDriver> CreateCachedDriverAsync(
        string intentReference,
        EmbeddingProviderInfo providerInfo)
    {
        var registry = AgentSemanticCompletionDefaultIntents.IsCanDoItAllRegistryReference(intentReference)
            ? AgentSemanticCompletionDefaultIntents.CreateCanDoItAllRegistry()
            : await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(intentReference, CancellationToken.None);

        IAgentTextEmbeddingGenerator embeddingGenerator = providerInfo.ProviderName.StartsWith("onnx:", StringComparison.Ordinal)
            ? new OnnxAgentTextEmbeddingGenerator(new OnnxAgentTextEmbeddingOptions
            {
                ModelDirectory = providerInfo.ModelDirectory,
            })
            : new LocalHashingAgentTextEmbeddingGenerator(new LocalHashingAgentTextEmbeddingOptions());

        var classifier = await AgentSemanticCompletionClassifier.CreateAsync(
            registry,
            embeddingGenerator,
            cancellationToken: CancellationToken.None);
        return new CachedSemanticCompletionDriver(classifier, embeddingGenerator);
    }

    private static string ResolveIntentReference(string intentPath)
    {
        return AgentSemanticCompletionDefaultIntents.IsCanDoItAllRegistryReference(intentPath)
            ? AgentSemanticCompletionDefaultIntents.CanDoItAllRegistryKey
            : SemanticCompletionSandboxPaths.ResolveExistingFile(intentPath);
    }

    private static string ResolveOnnxProviderName(string resolvedModelDirectory)
    {
        var normalizedDirectory = Path.TrimEndingDirectorySeparator(resolvedModelDirectory);
        var modelName = Path.GetFileName(normalizedDirectory);
        var ownerName = Path.GetFileName(Path.GetDirectoryName(normalizedDirectory));

        if (string.IsNullOrWhiteSpace(modelName))
        {
            return "onnx:local-model";
        }

        return string.IsNullOrWhiteSpace(ownerName)
            ? $"onnx:{modelName}"
            : $"onnx:{ownerName}/{modelName}";
    }

    private sealed record SemanticCompletionDriverCacheKey(
        string IntentFullPath,
        string ProviderName,
        string ModelDirectory);

    private sealed class CachedSemanticCompletionDriver : IAgentSemanticCompletionDriver, IDisposable
    {
        private readonly IAgentSemanticCompletionDriver _inner;
        private readonly IAgentTextEmbeddingGenerator _embeddingGenerator;

        public CachedSemanticCompletionDriver(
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

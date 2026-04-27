using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Metrics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;

public enum EmbeddingProviderMode
{
    Auto,
    Onnx,
    LocalHashing,
}

public sealed record EmbeddingProviderInfo(
    string ProviderName,
    string ModelDirectory,
    bool OnnxModelAvailable,
    string? FallbackReason);

public sealed record SandboxClassificationResult(
    AgentSemanticCompletionResult Result,
    EmbeddingProviderInfo Provider);

public sealed record SandboxBenchmarkResult(
    AgentSemanticCompletionBenchmarkReport Report,
    IReadOnlyList<string> Failures,
    EmbeddingProviderInfo Provider);

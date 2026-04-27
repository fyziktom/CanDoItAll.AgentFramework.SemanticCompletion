# Target Solution

## Pipeline

```mermaid
flowchart LR
    A[Agent output text] --> B[Normalize text]
    B --> C[Structured status extractor]
    C -->|typed status found| R[Return typed result]
    C -->|no typed status| G[Guard and rule layer]
    G -->|failure/refusal/negation hit| R
    G -->|no decisive guard| E[Local embedding generator]
    E --> M[Intent matcher]
    M --> P[Threshold and margin policy]
    P --> R[Typed classification result]
```

## Project responsibilities

### `CanDoItAll.AgentFramework.SemanticCompletion.Driver`

Owns the reusable driver code:

- typed status enum,
- request/result contracts,
- intent registry models,
- vector utilities,
- local embedding generator,
- guard/rule detector,
- classifier policy,
- benchmark metrics library,
- dependency-injection registration.

### `CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`

Owns local operator/testing surface:

- CLI command `classify`,
- CLI command `benchmark`,
- bundled fixtures copied to output,
- benchmark report output,
- threshold-sweep command if time allows.

### `CanDoItAll.AgentFramework.SemanticCompletion.Tests`

Owns proof:

- vector math tests,
- fixture schema tests,
- classifier tests,
- hard-negative tests,
- benchmark metric tests,
- minimal sandbox command smoke test if practical.

## Core API shape

Recommended public contracts:

```csharp
namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public enum AgentSemanticCompletionStatus
{
    Unknown,
    Completed,
    Failed,
    Blocked,
    NeedsHumanInput,
    InProgress,
    Refused
}

public enum AgentSemanticCompletionDecision
{
    Rejected,
    WeakMatch,
    Accepted
}

public sealed record AgentSemanticCompletionRequest(
    string Text,
    string? AgentId = null,
    string? ConversationId = null,
    string? StepId = null);

public sealed record AgentSemanticCompletionResult(
    AgentSemanticCompletionStatus Status,
    AgentSemanticCompletionDecision Decision,
    float Score,
    float Margin,
    string MatchedIntentKey,
    string MatchedPhrase,
    IReadOnlyList<AgentSemanticCompletionMatch> Matches,
    IReadOnlyList<string> GuardHits);

public interface IAgentSemanticCompletionDriver
{
    ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
        AgentSemanticCompletionRequest request,
        CancellationToken cancellationToken = default);
}
```

## Local embedding default

Implement a deterministic local vector provider:

- lowercase normalization,
- markdown/code-fence stripping,
- punctuation normalization,
- tokenization,
- phrase/synonym expansion from intent config,
- hashed token and character n-gram vector features,
- L2 normalization.

Recommended vector size: `512` or `1024`. The benchmark should record the selected value.

This provider is CPU-only, fast, and deterministic. It is enough for a local fallback benchmark and does not require model assets.

## Optional provider extension

Do not implement full ONNX support unless model/tokenizer assets are explicitly supplied. Add only a clean provider boundary and documentation for a future package such as:

- `CanDoItAll.AgentFramework.SemanticCompletion.Onnx`
- `OnnxAgentTextEmbeddingGenerator`
- CPU execution by default,
- optional DirectML/CUDA provider selected explicitly.

Missing assets must produce a clear configuration error, not silent fallback to cloud/Ollama.

## Classification policy

Recommended decision order:

1. Empty text → `Unknown` / `Rejected`.
2. Structured status field or JSON-like status if present and valid → typed result.
3. Refusal/failure/blocking/need-human guards → typed result.
4. Negation guard around completion words → not `Completed`.
5. Embedding top-k match against canonical phrases.
6. Accept only when score and margin pass configured thresholds.
7. Return weak match or unknown when confidence is insufficient.

Recommended default thresholds:

- Completed accept score: `0.84`
- Non-completed accept score: `0.80`
- Weak score: `0.74`
- Minimum margin: `0.04`
- Hard-negative false-completed tolerance: `0`

## Benchmark gates

The benchmark should fail the process if any of these gates fail:

- `completedPrecision < 0.90`
- `completedRecall < 0.80`
- `macroF1 < 0.80`
- `hardNegativeFalseCompleted > 0`

If Codex chooses a deterministic vectorization approach that cannot satisfy these thresholds honestly, it must lower the gate only with an explicit explanation and updated risk note. Prefer improving guards and canonical intents before lowering the gate.

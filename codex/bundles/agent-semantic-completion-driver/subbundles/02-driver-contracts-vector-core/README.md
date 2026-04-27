# Subbundle 02 — Driver Contracts And Vector Core

## Scope

Add typed public contracts and fast vector math.

## Required files

- `AgentSemanticCompletionStatus.cs`
- `AgentSemanticCompletionRequest.cs`
- `AgentSemanticCompletionResult.cs`
- `IAgentSemanticCompletionDriver.cs`
- `Embeddings/AgentTextEmbedding.cs`
- `Embeddings/IAgentTextEmbeddingGenerator.cs`
- `Vectors/VectorSimilarity.cs`
- `Vectors/VectorNormalizer.cs`
- tests under `tests/.../Vectors/`

## Acceptance criteria

- No raw string status decisions in public API.
- Cosine similarity is covered by unit tests.
- Zero-vector handling is explicit.
- Length mismatch throws a clear exception.
- Normalization does not mutate caller buffers unless the method name explicitly says it does.

## Implementation guidance

Use `ReadOnlySpan<float>` in vector helpers. Use `float[]` for stored embeddings unless a clear performance reason exists to add a more complex type.

## Execution status

Status: `Completed`

Entry gate: Passed. Phase 01 was completed with restore/build proof and this phase owns R03/R04 only.

Closure gate: Passed. Typed status/request/result/driver/embedding contracts were added, vector operations use `ReadOnlySpan<float>`, length mismatch throws a clear `ArgumentException`, zero vectors return explicit zero similarity, and normalization returns a new buffer unless `NormalizeInPlace` is called.

Proof:

- `dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore` - passed with 0 warnings and 0 errors.
- `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build` - passed 8 tests.

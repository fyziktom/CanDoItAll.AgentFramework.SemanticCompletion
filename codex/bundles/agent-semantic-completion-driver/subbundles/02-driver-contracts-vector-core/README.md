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

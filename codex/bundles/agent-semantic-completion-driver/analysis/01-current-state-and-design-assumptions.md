# Current State And Design Assumptions

## Current state

The supplied repository already has a hardened typed output-contract direction for Agent Framework workflows. That path is still the authoritative mechanism when an agent is configured to return structured DTOs. The semantic completion driver is not meant to replace typed DTOs.

The driver is a fallback / compatibility / telemetry utility for cases where:

- legacy or external agents return free-form text,
- agent output contains a human phrase rather than a typed status,
- the status field is missing but the text clearly indicates completion or failure,
- the system needs a fast local confidence signal without another model call.

## Key assumptions

- The first standalone version must run without internet, Ollama, or cloud APIs.
- The default path can use deterministic local vectorization for benchmarkability.
- A future local ONNX embedding provider should be easy to add, but it must not be required for the default benchmark.
- Classification must be conservative. A false `Completed` is more dangerous than an `Unknown`.
- Negation and failure guards must override semantic similarity.
- The benchmark must include hard negatives such as `not complete`, `cannot complete`, and `almost complete`.

## Why local hash embeddings are acceptable as the first default provider

A true sentence-transformer provider requires a tokenizer and model files. Those files are not available in this bundle and should not be silently downloaded. Therefore the first driver should include a deterministic local vector provider that can run everywhere:

- token normalization,
- synonym/phrase expansion from the intent registry,
- hashed token and character n-gram vectors,
- L2 normalization,
- cosine similarity.

This is not a replacement for an ONNX sentence embedding model. It is a local baseline and a benchmark harness that makes the driver usable and testable immediately.

## Future ONNX provider boundary

The driver should expose an `IAgentTextEmbeddingGenerator` abstraction. A future provider may use ONNX Runtime CPU, DirectML, or CUDA through a separate package/project. The default implementation must stay dependency-light and deterministic.

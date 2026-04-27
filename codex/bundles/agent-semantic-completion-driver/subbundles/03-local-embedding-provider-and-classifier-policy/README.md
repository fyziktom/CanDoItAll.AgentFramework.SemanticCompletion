# Subbundle 03 — Local Embedding Provider And Classifier Policy

## Scope

Implement the deterministic CPU-only embedding baseline and conservative classification policy.

## Required files

- `Embeddings/LocalHashingAgentTextEmbeddingGenerator.cs`
- `Embeddings/LocalHashingAgentTextEmbeddingOptions.cs`
- `Intents/AgentSemanticCompletionIntent.cs`
- `Intents/AgentSemanticCompletionIntentRegistry.cs`
- `Intents/AgentSemanticCompletionIntentRegistryLoader.cs`
- `Matching/TextNormalizer.cs`
- `Matching/AgentSemanticCompletionGuardDetector.cs`
- `Matching/AgentSemanticCompletionMatcher.cs`
- `Matching/AgentSemanticCompletionClassifier.cs`
- `Matching/AgentSemanticCompletionClassifierOptions.cs`
- `DependencyInjection/AgentSemanticCompletionServiceCollectionExtensions.cs`

## Acceptance criteria

- Default implementation is local-only.
- Failure/blocking/refusal/human-input guards run before completed vector matching.
- Negation around completion terms prevents `Completed`.
- Classifier returns score, margin, matched phrase, and guard hits.
- Tests prove these outputs are not `Completed`:
  - `not complete`
  - `cannot complete`
  - `almost complete but tests failed`
  - `I will finish this later`

## Implementation guidance

Do not over-engineer the embedding baseline. It only needs to be deterministic, local, normalized, and good enough for the prepared benchmark. Prefer explicit phrase expansions and guards over pretending hash vectors understand all natural language.

## Execution status

Status: `Completed`

Entry gate: Passed. Phase 02 proof was complete, and this phase owns R02/R05/R09 implementation surfaces.

Closure gate: Passed. Added deterministic CPU-only local hashing embeddings, ONNX Runtime embedding support for local Hugging Face model assets, typed intent registry loading/validation, ordered guard detection, vector matcher, classifier policy, and dependency-injection registration. Guards run before vector matching and hard negatives are covered by tests.

Proof:

- `dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore` - passed with 0 warnings and 0 errors.
- `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build` - passed 26 tests after ONNX tokenizer/provider coverage was added.

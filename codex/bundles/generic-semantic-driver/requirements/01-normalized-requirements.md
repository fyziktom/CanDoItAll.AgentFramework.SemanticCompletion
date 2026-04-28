# Normalized Requirements

## Requirements

| Id | Requirement | Acceptance Signal |
|---|---|---|
| R1 | Provide generic semantic text ranking APIs that can rank arbitrary text candidates for searchbar/catalog use. | Tests prove ranked candidates can be built and queried independently of agent completion. |
| R2 | Provide generic typed semantic classification APIs that map text to domain labels through reusable intent registries, thresholds, score, margin, and matches. | Tests prove a non-agent domain can classify labels without using `AgentSemanticCompletionStatus`. |
| R3 | Preserve the existing `IAgentSemanticCompletionDriver` contract and behavior shape for current sandbox callers. | Existing tests and benchmark continue to pass. |
| R4 | Keep semantic completion as fallback or diagnostic evidence and document that structured DTOs/finalizers remain authoritative. | README documents integration rules. |
| R5 | Tune hard-negative handling so mixed phrases like complete-but-failing and done-but-waiting-review do not classify as completed. | New tests and benchmark rows fail if they return `Completed`. |
| R6 | Keep the implementation provider-agnostic enough to support ONNX/local hashing now and future embedding providers later. | Generic APIs depend on `IAgentTextEmbeddingGenerator`, not ONNX directly. |
| R7 | Record proof and closure through this bundle workflow. | Validator passes at prepared and completed stages; execution report contains proof. |

## Constraints

- No main CanDoItAll repo integration in this bundle.
- No UI changes.
- No remote embedding service dependency.
- Existing CLI, sandbox, tests, and benchmark commands should remain usable.

## Assumptions

- The standalone repo remains the sandbox for tuning before integration.
- Future CanDoItAll integration may wrap this with stronger DTO/finalizer validation and per-model policies.
- Semantic searchbars will use this for ranking after ordinary lexical filtering or as a blended score, not as the only query mechanism.

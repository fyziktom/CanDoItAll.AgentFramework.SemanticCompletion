# Current State

## Standalone Driver

The current standalone driver exposes `IAgentSemanticCompletionDriver` and classifies text into `AgentSemanticCompletionStatus` values. It uses:

- Intent registry with canonical phrases, positive terms, thresholds, and guard phrases.
- `LocalHashingAgentTextEmbeddingGenerator` and optional ONNX MiniLM embeddings.
- `AgentSemanticCompletionMatcher` for phrase similarity.
- `AgentSemanticCompletionGuardDetector` for conservative completion gates.
- Benchmark fixtures and CLI proof through the sandbox project.

Important source references:

- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\IAgentSemanticCompletionDriver.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionClassifier.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionMatcher.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionGuardDetector.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Embeddings\IAgentTextEmbeddingGenerator.cs`

## Main CanDoItAll Agent Integration

The main app already has authoritative structured contracts and finalizer validation. This semantic layer must not replace them.

Relevant source references:

- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Models\OutputContracts\AgentOutputContracts.cs`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Core\OutputContracts\AgentOutputValidatorRegistry.cs`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Core\Finalizers\AgentFinalizerPolicy.cs`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Core\Execution\AgentFrameworkWorkspaceExecutionService.ExecutionRuns.cs`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Maf\Runtime\MafAgentRuntime.AgentFactory.cs`

## Reuse Opportunities

- Agent fallback/double-check for smaller local models.
- Recovery category classification when structured output repair fails.
- Capability, provider, agent, project, and knowledge search ranking.
- Branch outcome and tool-decision classification.
- Artifact/evidence sufficiency hints.

## Current Weakness

The positive completion guard can accept phrases where completion and failure/waiting terms coexist, for example `Implementation is complete but tests are still failing`. This must be tuned before deeper integration.

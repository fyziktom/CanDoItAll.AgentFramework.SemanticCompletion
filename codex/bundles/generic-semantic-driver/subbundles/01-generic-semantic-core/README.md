# 01 Generic Semantic Core

## Status

Completed.

## Objective

Add reusable semantic text ranking and typed classification APIs that are independent of agent-completion status.

## Covered Inputs

- Make the driver more generic and flexible.
- Support future searchbar/catalog use.

## Prerequisites

- Existing driver project builds.
- `IAgentTextEmbeddingGenerator` remains available.

## Exact Source References

- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Embeddings\IAgentTextEmbeddingGenerator.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionMatcher.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Vectors\VectorSimilarity.cs`

## Deliverables

- Generic semantic candidate ranker.
- Generic typed classifier and registry types.
- Factory or construction pattern using `IAgentTextEmbeddingGenerator`.
- Tests for non-agent ranking/classification.

## Dependency Impact

Critical foundation. Subbundles 02 and 03 depend on this work being domain-neutral and testable.

## Validation Depth

Unit tests with local hashing are sufficient for this non-UI foundation.

## Implementation Steps

1. Add generic semantics types under the driver project.
2. Reuse existing embeddings and vector similarity.
3. Add tests with a non-agent enum domain.
4. Keep existing agent APIs compiling.

## Scope Exceptions

No vector database or persistent index is added in this bundle.

## Do Not Do

- Do not integrate into the main CanDoItAll app.
- Do not add cloud embedding providers.

## Acceptance Checklist

- Generic ranker has no agent-completion dependency.
- Generic classifier has no agent-completion dependency.
- Tests cover the generic APIs.

## Proof Required

- Targeted generic tests passed with `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --filter "FullyQualifiedName~Semantics"`.
- Full test suite remains required before final closure.

## Browser Validation Logging

N/A - no UI changes.

## Progression Gate

Proceed only if generic APIs are independent from `AgentSemanticCompletionStatus` and existing tests still compile.

## Suggested Agent Prompt

Implement the generic semantic ranker/classifier core in the driver project, then add focused tests proving non-agent use.

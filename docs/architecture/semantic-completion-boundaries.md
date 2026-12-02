# Semantic completion publishing boundaries

Status: accepted for the publishing-preparation refactor (2026-07-26)

## Evidence and release gate

This decision is based on the full-solution CodeAnalytics snapshot
`snap-20260726190855-7be0776f` and the Driver-only snapshot
`snap-20260726191901-ef8790ca`.

The source-project graph is acyclic. These constraints are checked by the
repository validation and classification tests:

- the Sandbox consumes BaseLib from the pinned Components submodule;
- non-normalized embedding vectors must use full cosine similarity;
- the agent classifier must delegate to the generic semantic classifier;
- the ONNX native dependency must not be forced on core Driver consumers;
- dependency injection must not synchronously block on asynchronous
  classifier construction;
- structured status input must reject `Unknown`, numeric enum values, and
  undefined statuses;
- the supported packages must contain consumer-facing READMEs, SPDX MIT
  license metadata, and the corporate package icon.

## Responsibility inventory

| Boundary | Owns | Does not own |
| --- | --- | --- |
| `CanDoItAll.AgentFramework.SemanticCompletion.Driver` | public completion contracts, generic semantic ranking/classification, the thin agent adapter, deterministic local embeddings, guard policy, metrics, and DI convenience | ONNX Runtime, model acquisition, UI |
| `CanDoItAll.AgentFramework.SemanticCompletion.Onnx` | ONNX generator/options, WordPiece tokenization, and explicit Hugging Face model acquisition | classification policy, agent status semantics, UI |
| Sandbox | interactive UI, CLI, provider selection, driver caching, and operator workflows | reusable classification or provider implementations |
| Tests | behavioral, architecture, DI, benchmark, and package-boundary proof | production behavior |

`Metrics` remains in Driver for the initial pre-1.0 package because the
benchmark report is part of the current public evaluation workflow. A separate
Evaluation package is deferred until its independent consumers and versioning
needs are demonstrated.

An Abstractions-only assembly is intentionally not introduced. Provider
authors can reference the lightweight Driver after ONNX Runtime is extracted,
and another assembly would not currently create an independent release
boundary.

## Target dependency direction

```text
Driver
  ^
  |
Onnx
  ^        ^
  |        |
Sandbox ---+---- BaseLib (pinned submodule)

Tests -> Driver + Onnx
```

No production project may reference the Sandbox. Driver must not reference
ONNX Runtime or the Onnx project. BaseLib is a pinned source dependency of
the Sandbox only.

## Design and pattern selection records

### Agent classifier adapter

**Problem:** agent ranking, thresholds, margins, and result decisions duplicate
the generic classifier and have already drifted in vector normalization.

**Selection:** Adapter. `AgentSemanticCompletionClassifier` compiles the agent
registry into an immutable `SemanticIntentRegistry<AgentSemanticCompletionStatus>`,
delegates classification to `ISemanticClassifier<T>`, and maps the generic
result to the agent result contract.

**Rejected:** retaining two independent algorithms. It is slightly simpler
locally but leaves two correctness and maintenance paths.

### Guard policy pipeline

**Problem:** precedence-sensitive guard policy and structured status parsing
are concentrated in one broad class.

**Selection:** a small ordered Chain of Responsibility behind
`IAgentSemanticCompletionGuardDetector`, with a pure structured-status reader.
Hard-negative rules run before accepted structured status, and explicit
completion evidence runs last. Rule ordering is constructor-visible and can be
tested without changing the detector.

**Rejected:** splitting the detector into partial files. Partials would hide,
rather than reduce, the responsibility concentration.

### Asynchronous construction

**Problem:** DI currently calls `GetAwaiter().GetResult()` while resolving a
singleton.

**Selection:** an internal asynchronous lazy driver. Service resolution remains
synchronous and cheap; the first `ClassifyAsync` builds one classifier, and
concurrent callers await the same task. Default services use `TryAdd` so a
consumer-supplied embedding generator or guard detector wins.

**Rejected:** a service-locator call on every classification and synchronous
blocking during service resolution.

### Provider package boundary

**Problem:** the core Driver currently carries Microsoft.ML.OnnxRuntime and
network/filesystem acquisition for every consumer.

**Selection:** Dependency Inversion plus an Adapter package. Driver owns the
embedding contract and deterministic local implementation. Onnx implements
that contract and alone references Microsoft.ML.OnnxRuntime.

**Rejected:** a generic `Common` project. The extracted types have one cohesive
provider responsibility, not cross-cutting ownership.

## Public API policy

Only contracts and supported extension points should be public. Parsing,
catalog compilation, candidate records, vector helpers, and async-lazy
composition helpers remain internal unless a consumer scenario proves an
external seam is required. Public types receive XML documentation before a
stable 1.0 release; package generation emits XML documentation now so omissions
are visible without making warnings fatal during this preparation pass.

Registry inputs are copied into immutable semantic catalogs during classifier
construction. Mutating a caller-owned registry after construction must not
change the classifier.

Embedding comparisons always use bounded cosine similarity. A provider profile
is descriptive metadata; correctness must not depend on a provider claiming
that its output is normalized.

## Acceptance proof

Publication preparation is complete only when all of the following pass:

1. restore uses the repository `NuGet.config` and no sibling source checkout;
2. Release build and the entire test suite pass;
3. an unnormalized fake embedding provider produces bounded, correctly ordered
   scores;
4. structured status tests reject malformed JSON, numeric values, `Unknown`,
   and undefined values;
5. direct guard precedence and custom-rule tests pass;
6. concurrent first use constructs one classifier and consumer DI overrides
   are preserved;
7. the 111-case benchmark meets its existing thresholds;
8. Driver has no ONNX Runtime dependency and the Onnx package does;
9. packages contain the exact requested version, package README, SPDX MIT
   license metadata, and corporate icon;
10. a fresh architecture snapshot has no project-reference errors or cycles.


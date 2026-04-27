# Normalized Requirements

## R01 — Standalone solution and naming

Severity: Critical

Create a standalone `.slnx` using CanDoItAll naming conventions.

Acceptance criteria:

- Solution is named `CanDoItAll.AgentFramework.SemanticCompletion.slnx`.
- Driver project is `CanDoItAll.AgentFramework.SemanticCompletion.Driver`.
- Sandbox project is `CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`.
- Test project is `CanDoItAll.AgentFramework.SemanticCompletion.Tests`.
- Projects are grouped under `/src/` and `/tests/` in the `.slnx`.
- Target framework follows the repo convention: `net10.0` unless the environment cannot support it; any deviation must be documented.

## R02 — Local-only default runtime

Severity: Critical

The default implementation must not call external services or require Ollama/model downloads.

Acceptance criteria:

- Default embedding generator is deterministic and local.
- No HTTP clients are used for classification.
- No environment variable or external endpoint is needed for benchmark execution.
- Missing optional model files cannot silently switch to a cloud or Ollama provider.

## R03 — Typed driver contracts

Severity: Critical

Expose strongly typed contracts for semantic completion classification.

Acceptance criteria:

- Add `AgentSemanticCompletionStatus` enum with at least: `Unknown`, `Completed`, `Failed`, `Blocked`, `NeedsHumanInput`, `InProgress`, `Refused`.
- Add typed request/result records.
- Add `IAgentSemanticCompletionDriver`.
- Add `IAgentTextEmbeddingGenerator` and typed embedding result.
- Avoid using raw strings for status decisions.

## R04 — Efficient vector operations

Severity: High

Implement fast CPU vector similarity suitable for small intent registries.

Acceptance criteria:

- Cosine similarity accepts `ReadOnlySpan<float>`.
- Length mismatch is explicit error.
- Normalized vectors can use dot product directly.
- Vector generation normalizes vectors once before storage.
- Tests cover identical, orthogonal, opposite, zero, and length-mismatch cases.

## R05 — Conservative classification policy

Severity: Critical

The driver must prevent dangerous false `Completed` classifications.

Acceptance criteria:

- Rule/guard layer runs before embedding similarity.
- Failure, blocking, refusal, and negation guards override completed similarity.
- Top-score threshold and top-vs-runner-up margin are configurable.
- Weak matches return `Unknown` or a weak result, not authoritative `Completed`.
- Tests cover hard negatives with words such as `complete`, `done`, and `finished`.

## R06 — Prepared sandbox data

Severity: High

Sandbox must include prepared canonical intents and benchmark cases.

Acceptance criteria:

- Intent fixture is copied into sandbox output or embedded as content.
- Benchmark JSONL fixture is included.
- Fixture schema is typed and validated.
- Fixture load errors are explicit and actionable.

## R07 — Benchmark CLI and metrics

Severity: High

Sandbox must run a deterministic benchmark that reports useful metrics.

Acceptance criteria:

- Sandbox command supports `classify --text "..."`.
- Sandbox command supports `benchmark --dataset <path> --intents <path>`.
- Benchmark reports accuracy, macro precision, macro recall, macro F1, per-status metrics, confusion matrix, threshold/margin settings, and hard-negative false-completed count.
- Benchmark exits non-zero if configured thresholds fail.
- Benchmark can write JSON and Markdown reports.

## R08 — Tests and closure proof

Severity: High

Add unit tests and a truthful validation report.

Acceptance criteria:

- Tests cover vector math, intent loading, guardrails, classification, benchmark metric calculations, and CLI smoke behavior where practical.
- Release build passes.
- Test commands and benchmark commands are recorded in `VALIDATION_REPORT.md`.
- Do not claim success for commands that were not run.

## R09 — Future integration readiness

Severity: Medium

Keep the standalone driver easy to integrate into CanDoItAll later.

Acceptance criteria:

- Public API does not depend on console-specific types.
- Driver can be registered through dependency injection.
- Driver uses typed options compatible with `Microsoft.Extensions.Options`.
- Documentation describes future adapter points into `CanDoItAll.AgentFramework.Core`.

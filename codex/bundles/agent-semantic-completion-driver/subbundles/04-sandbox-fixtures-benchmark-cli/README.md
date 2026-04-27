# Subbundle 04 — Sandbox Fixtures And Benchmark CLI

## Scope

Copy fixture data into the sandbox and implement CLI commands for classification and benchmark execution.

## Required files

- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Program.cs`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json`
- `Metrics/AgentSemanticCompletionBenchmarkCase.cs`
- `Metrics/AgentSemanticCompletionBenchmarkRunner.cs`
- `Metrics/AgentSemanticCompletionBenchmarkReport.cs`
- `Metrics/ConfusionMatrix.cs`

## Acceptance criteria

- `classify --text "work is complete"` prints a typed result and score.
- `benchmark` loads the fixtures and prints deterministic metrics.
- Benchmark computes per-status precision, recall, and F1.
- Benchmark computes macro precision, recall, and F1.
- Benchmark prints hard-negative false-completed count.
- Benchmark exits non-zero if thresholds in `benchmark-thresholds.json` fail.

## Fixture handling

Use the fixture files from this bundle exactly as the initial sandbox data. Do not regenerate or shrink them unless the change is documented.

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

## Execution status

Status: `Completed`

Entry gate: Passed. Phase 03 proof was complete, and this phase owns R06/R07 sandbox fixtures, CLI, and benchmark metrics.

Closure gate: Passed. Copied the prepared fixtures exactly into sandbox `Data/`, implemented `classify`, `benchmark`, and `download-model` commands, added benchmark metrics/confusion matrix/threshold gate logic, and captured benchmark proof reports for both the original local path and ONNX provider.

Proof:

- `dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore` - passed with 0 warnings and 0 errors.
- `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build` - passed 26 tests.
- `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "work is complete"` - returned `Status: Completed`.
- `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json` - passed gates with 72/72 correct and 0 hard-negative false completed cases.
- `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --embedding onnx --model-dir .models/Xenova/all-MiniLM-L12-v2 --text "work is complete"` - returned `Status: Completed` with provider `onnx:Xenova/all-MiniLM-L12-v2`.
- `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --embedding onnx --model-dir .models/Xenova/all-MiniLM-L12-v2 --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json` - passed gates with 72/72 correct and 0 hard-negative false completed cases.
- Proof artifact: `codex/bundles/agent-semantic-completion-driver/proof/benchmark-phase04.md`.
- ONNX proof artifact: `codex/bundles/agent-semantic-completion-driver/proof/benchmark-onnx.md`.

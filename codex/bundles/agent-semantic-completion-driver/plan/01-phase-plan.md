# Phase Plan

## Execution order

| Phase | Subbundle | Critical foundation | Requirements |
|---|---|---:|---|
| 01 | `01-standalone-slnx-and-project-layout` | Yes | R01, R08 |
| 02 | `02-driver-contracts-vector-core` | Yes | R03, R04 |
| 03 | `03-local-embedding-provider-and-classifier-policy` | Yes | R02, R05, R09 |
| 04 | `04-sandbox-fixtures-benchmark-cli` | Yes | R06, R07 |
| 05 | `05-tests-docs-and-integration-readiness` | Yes | R08, R09 |

## Dependency map

```mermaid
flowchart TD
    S01[01 Standalone solution] --> S02[02 Contracts and vector core]
    S02 --> S03[03 Local embedding and classifier]
    S03 --> S04[04 Sandbox data and benchmark]
    S04 --> S05[05 Tests docs and integration readiness]
```

## Gate rules

- Phase 01 must build a minimal empty solution before deeper implementation.
- Phase 02 must prove vector math before classifier thresholds are tuned.
- Phase 03 must prove hard negatives before the benchmark gate can close.
- Phase 04 must make benchmark output deterministic and inspectable.
- Phase 05 must run the final build, tests, and benchmark command and update `VALIDATION_REPORT.md`.

## Required commands

Run these from the standalone solution root:

```bash
dotnet --info
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

If the local SDK is not available, record the blocker. Do not claim success without command output.

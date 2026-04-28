# Phase Plan

## Subbundle Dependency Map

```mermaid
flowchart TD
    S1["01 Generic Semantic Core"]
    S2["02 Agent Completion Adapter And Guards"]
    S3["03 Tests Docs And Readiness"]
    S1 --> S2
    S1 --> S3
    S2 --> S3
```

## Critical Subbundles

- `01-generic-semantic-core`: Critical foundation. If generic ranking/classification is wrong or agent-specific, later reuse claims are invalid.
- `02-agent-completion-adapter-and-guards`: Critical foundation for safe fallback behavior. If hard negatives still complete, future integration must not proceed.

## Phase Gates

| Subbundle | Entry Gate | Progression Gate |
|---|---|---|
| 01 Generic Semantic Core | Existing driver files and embedding abstraction are present. | Generic tests pass and no agent-completion API is broken. |
| 02 Agent Completion Adapter And Guards | Subbundle 01 complete. | Mixed-status hard negatives do not classify as completed. |
| 03 Tests Docs And Readiness | Subbundles 01 and 02 complete. | Full test suite, benchmark, docs, and bundle closure pass. |

## Validation Commands

```powershell
python codex/bundles/generic-semantic-driver/scripts/validate_bundle.py --stage prepared
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release
dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
python codex/bundles/generic-semantic-driver/scripts/validate_bundle.py --stage completed
```

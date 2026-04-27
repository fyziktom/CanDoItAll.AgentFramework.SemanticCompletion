# Codex QA Prompt — Agent Semantic Completion Driver

You are independently reviewing the implemented standalone semantic completion driver.

Read:

- `requirements/01-normalized-requirements.md`
- `architecture/01-target-solution.md`
- `fixtures/agent-semantic-completion-benchmark.jsonl`
- implementation files under the standalone solution
- `VALIDATION_REPORT.md`

## QA mission

Verify that the implementation is safe to use as a local fallback status driver and that it does not silently depend on another LLM, Ollama, or cloud service.

## Checks

1. Confirm the solution/project names match the bundle naming.
2. Confirm default classification is local-only.
3. Confirm the driver uses typed statuses and typed results.
4. Confirm vector similarity tests cover zero vectors and length mismatch.
5. Confirm hard negatives containing `complete`, `done`, or `finished` are not accepted as `Completed`.
6. Confirm benchmark metrics include macro F1 and completed precision/recall.
7. Confirm benchmark exits non-zero when gates fail.
8. Confirm `VALIDATION_REPORT.md` contains exact commands and honest outcomes.

## Required QA commands

Run:

```bash
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

## QA output

Report:

- pass/fail verdict,
- exact commands run,
- benchmark numbers,
- any false-completed examples,
- any dependency or architecture concerns,
- required fixes before integration.

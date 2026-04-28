# 02 Agent Completion Adapter And Guards

## Status

Completed.

## Closure Proof

- `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --filter "FullyQualifiedName~AgentSemanticCompletionClassifierTests"` passed. Result: 25 passed, 0 failed.
- `dotnet run --configuration Release --project src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "Implementation is complete but tests are still failing."` returned `Status: Failed`.
- `dotnet run --configuration Release --project src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "Implementation done; waiting for review."` returned `Status: NeedsHumanInput`.
- `dotnet run --configuration Release --no-build --project src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\Data\agent-semantic-completion-benchmark.jsonl --thresholds src\CanDoItAll.AgentFramework.SemanticCompletion.Sandbox\Data\benchmark-thresholds.json` passed with 111 total cases and 0 hard-negative false completed.

## Objective

Preserve the existing agent-completion driver while tuning conservative fallback behavior for hard negatives.

## Covered Inputs

- Use as fallback or double check for smaller local models.
- Tune before any main app integration.

## Prerequisites

- Subbundle 01 complete.

## Exact Source References

- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionClassifier.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Matching\AgentSemanticCompletionGuardDetector.cs`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\src\CanDoItAll.AgentFramework.SemanticCompletion.Driver\Intents\Defaults\agent-semantic-completion-candoitall-defaults.json`
- `C:\repositories\CanDoItAll.AgentFramework.SemanticCompletion\tests\CanDoItAll.AgentFramework.SemanticCompletion.Tests\Matching\AgentSemanticCompletionClassifierTests.cs`

## Deliverables

- Agent completion API remains compatible.
- Mixed completion/failure text is not completed.
- Done-but-waiting-review text is not completed.
- Benchmark fixture includes the new hard negatives.

## Dependency Impact

Critical foundation for future fallback use. If this gate fails, the semantic result cannot be trusted even as a double-check signal.

## Validation Depth

Unit tests plus benchmark execution.

## Implementation Steps

1. Add hard-negative tests for mixed completion/failure and waiting-review cases.
2. Tune guard rules and default intent phrases.
3. Add benchmark rows.
4. Run targeted and full validation.

## Scope Exceptions

This does not solve all possible natural-language contradictions. It adds concrete coverage for known failures and keeps the benchmark path open for more tuning.

## Do Not Do

- Do not mark semantic completion as authoritative.
- Do not weaken hard-negative threshold tolerance.

## Acceptance Checklist

- New hard-negative tests pass.
- Benchmark hard-negative false completed remains zero.
- Existing CLI classify command still works.

## Proof Required

- Targeted tests pass.
- Benchmark command passes.

## Browser Validation Logging

N/A - no UI changes.

## Progression Gate

Proceed only if the known adversarial strings do not classify as `Completed`.

## Suggested Agent Prompt

Tune the agent completion adapter conservatively and prove it with hard-negative tests and benchmark rows.

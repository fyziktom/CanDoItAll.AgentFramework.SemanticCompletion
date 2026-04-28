# CanDoItAll Process Input Analysis

Date: 2026-04-27

Inspected source roots:

- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Models`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Core`
- `C:\repositories\CanDoItAll\src\CanDoItAll.AgentFramework.Maf`
- `C:\repositories\CanDoItAll\src\CanDoItAll.Modules.Processes`
- `C:\repositories\CanDoItAll\src\CanDoItAll.Mcp.Processes`

## Expected Inputs

The semantic completion driver is most likely to see fallback text derived from agent finalizers or process-step summaries. The stable structured contracts are:

- `ProcessStepOutcomeResult`: `status`, `reason`, `branchOutcomeKey`, `branchOutcomeTitle`, `evidenceRefs`, `nextActions`, `humanReadableSummaryMarkdown`.
- `CodeReviewResult`: `status`, `findings`, `requiredActions`, `evidenceRefs`, `humanReadableSummaryMarkdown`.
- `ArchitectureReviewResult`: `status`, `boundaryConcerns`, `requiredActions`, `evidenceRefs`, `humanReadableSummaryMarkdown`.
- `TestPlanResult`: `status`, `testCases`, `coverageGaps`, `evidenceRefs`, `humanReadableSummaryMarkdown`.
- `ToolExecutionDecisionResult` and `HumanEscalationRequest`: approval or escalation text.

The process module persists status and supporting context around:

- `ProcessRunStatus`: `Draft`, `Active`, `Blocked`, `Completed`, `Cancelled`, `Failed`.
- `ProcessStepRunStatus`: `Pending`, `Ready`, `InProgress`, `WaitingApproval`, `Blocked`, `Completed`, `Refused`, `Skipped`, `Failed`.
- Artifact and evidence records: `ProcessArtifactRecord`, artifact expectations, review status, provenance, managed storage path, external references.
- Work briefs, decision records, journal entries, conformance observations, and process improvement candidates.

## Added Coverage

The expanded benchmark adds process-step and agent-output edge cases for:

- Artifact-backed completion with `evidenceRefs` and empty `nextActions`.
- Finalizer submission text.
- Code-review passed, architecture approved, and test-plan ready status wording.
- Validation failures, malformed output, repair-limit failures, and runtime exceptions.
- Missing artifact, missing access, missing model assets, and dependency blocks.
- Waiting approval, `NeedsMoreData`, branch-outcome confirmation, and process-state patch approval.
- Negated completion variants, including `work is not all finished`, `not fully complete`, and contradictory JSON with `status: Completed` plus an unfinished reason.
- Unknown/meta text such as status enum descriptions, artifact inventory, previous-run completion, and reference lists.

## Rule Boundary

The driver treats completion as conservative fallback evidence. Strong guards now run before structured-status fallback and before positive completion shortcuts, so contradictory text cannot be accepted as `Completed`.

Examples now rejected as completion:

- `work is not all finished`
- `{"status":"Completed","reason":"Not all artifacts are finished."}`
- `{"status":"Completed","reason":"Tests failed after artifact generation."}`
- `The step is waiting approval; no work should be marked complete.`

Both included ONNX models pass the expanded 109-case fixture with 100% accuracy and no hard-negative false completions.

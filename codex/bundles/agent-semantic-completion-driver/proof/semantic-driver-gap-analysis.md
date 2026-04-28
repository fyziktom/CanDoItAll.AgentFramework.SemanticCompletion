# Semantic Driver Gap Analysis

Date: 2026-04-28

## Source Signals Reviewed

Reviewed CanDoItAll process and agent contracts under `C:\repositories\CanDoItAll\src`:

- `AgentOutputContracts.cs`: `ProcessStepOutcomeResult`, `CodeReviewResult`, `ArchitectureReviewResult`, `TestPlanResult`, `ToolExecutionDecisionResult`, and `HumanEscalationRequest`.
- `AgentFinalizerPolicy.cs`: required finalizer tool names such as `submit_process_step_outcome`, `submit_code_review_result`, and related structured result finalizers.
- `ProcessRuntimeModels.cs`: persisted process and step statuses, artifact records, trust metadata, evidence refs, and run journal data.
- `AgentRecoveryModels.cs`: recovery categories including invalid structured output, missing finalizer, provider failure, build/test/browser proof failure, QA rejection, artifact missing, permission denied, and timeout.
- `Enums.cs`: shared execution state, run outcome, and approval statuses.

## Covered By This Driver

The driver now has an embedded default registry for the CanDoItAll cooperation path. It safely classifies terminal and non-terminal fallback text for:

- Completed process-step outputs with finalizer submission, evidence refs, proof receipts, and successful execution outcomes.
- Failed outputs caused by invalid structured output, missing or invalid finalizers, critical tool failure, provider failure, browser proof failure, QA rejection, timeout, repeated tool loops, build failures, and test failures.
- Blocked outputs caused by missing access, permission denial, protected paths, missing required tools, unavailable providers, missing model assets, or capability gaps.
- Human-input waits for approval, human escalation, manual rerun directives, and branch outcome confirmation.
- In-progress states for running, preparing, persisting, waiting on tools, scheduled retries, provider fallback retries, proof reruns, format repair, and process launch provisioning.
- Refusal and policy/tool-denial responses.

The completion path remains conservative. Guard rules run before structured JSON status and vector matching, so text such as `work is not all finished` or `{"status":"Completed","reason":"Tests failed."}` cannot be accepted as completed.

## Useful Follow-Up Semantic Jobs

These should be separate typed semantic classifiers rather than extra meanings overloaded onto `AgentSemanticCompletionStatus`:

- Evidence sufficiency: compare required artifact/evidence expectations against `evidenceRefs`, proof receipts, and artifact records.
- Finalizer consistency: validate that status, reason, evidence, next actions, branch outcome, and human-readable summary agree with each other.
- Recovery category selection: map fallback text to `AgentFailureCategory` for targeted retry, repair, or escalation.
- Branch outcome classification: identify which process branch was chosen when the agent provides natural-language branch text.
- Tool decision classification: distinguish allow, deny, and needs-human-approval outcomes from normal process-step completion.
- Artifact trust and provenance: classify artifact sensitivity, managed-storage expectations, external-reference safety, and trust status.
- Process launch readiness: determine whether a prepared process has enough inputs, tools, model assets, and permissions to start.
- QA and review detail: preserve granular review statuses such as passed, needs changes, rejected, blocked, and evidence missing.

Recommendation: keep this driver deterministic and local with ONNX embeddings plus guard rules. Use it as fallback and telemetry around agent/process cooperation, and add narrowly typed semantic drivers for the jobs above when those behaviors are wired into CanDoItAll.

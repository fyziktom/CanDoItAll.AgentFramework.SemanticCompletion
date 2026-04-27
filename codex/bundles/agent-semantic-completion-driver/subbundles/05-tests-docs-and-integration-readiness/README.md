# Subbundle 05 — Tests, Docs, And Integration Readiness

## Scope

Close the implementation with tests, validation report, and future integration notes.

## Required files

- `VALIDATION_REPORT.md`
- tests for fixture parsing, classifier, benchmark metrics, and hard negatives
- README section describing future CanDoItAll integration

## Acceptance criteria

- Release build result is recorded.
- Unit test result is recorded.
- Sandbox classify command result is recorded.
- Sandbox benchmark result is recorded.
- Benchmark gates pass or exact blockers are documented.
- No default external service dependencies are present.
- Future integration notes identify how the driver can become an Agent Framework service later.

## Future integration note

Document the likely future adapter path:

- inject `IAgentSemanticCompletionDriver` into the Agent Framework execution layer,
- use it only as fallback/telemetry when typed structured output is missing,
- never let it override a validated typed DTO,
- store score, matched phrase, and guard hits for diagnostics.

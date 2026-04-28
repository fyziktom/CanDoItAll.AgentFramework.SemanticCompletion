# Assumptions And Risks

## Critical Path Risks

- Generic APIs may become too abstract and make the current agent-completion use case harder to maintain.
- Hard-negative fixes may overfit a few strings instead of improving conservative behavior generally.
- Searchbar reuse may be oversold if the API only fits intent classification and not arbitrary candidate ranking.

## Validation Risks

- The existing benchmark is curated and not a substitute for real CanDoItAll transcripts.
- ONNX and local hashing can disagree on edge cases.
- A passing unit test does not prove a future CanDoItAll integration will use the fallback correctly.

## Reopen Triggers

- Any new test shows a hard negative accepted as `Completed`.
- Generic APIs require agent-specific types to rank or classify non-agent text.
- Existing CLI or sandbox benchmark commands break.
- The docs imply semantic fallback can override structured DTO/finalizer validation.

## Mitigations

- Keep generic APIs small and provider-agnostic.
- Keep the old `IAgentSemanticCompletionDriver` shape intact.
- Add explicit mixed-status hard negatives.
- Document future integration rules and searchbar usage boundaries.

# QA Prompt

Validate that the generalized driver is useful and conservative.

Check:

- Generic text ranking can serve search/catalog candidates.
- Generic typed classification works for a non-agent enum.
- Existing agent completion benchmark still passes.
- Hard negatives with mixed completion and failure/waiting wording are not `Completed`.
- README tells future integrators to treat semantic output as fallback or telemetry only.

Browser validation is N/A for this bundle because no UI is changed.

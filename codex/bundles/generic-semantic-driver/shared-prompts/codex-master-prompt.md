# Master Implementation Prompt

Implement the generic semantic driver bundle phase by phase.

Rules:

- Preserve existing `IAgentSemanticCompletionDriver` compatibility.
- Do not make semantic fallback authoritative over structured DTOs/finalizers.
- Keep generic APIs independent of `AgentSemanticCompletionStatus`.
- Add tests before declaring a subbundle closed.
- Update the execution report immediately after proof runs.

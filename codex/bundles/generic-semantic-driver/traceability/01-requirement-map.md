# Requirement Map

| Requirement | Owning Subbundle | Source Input | Planned Proof |
|---|---|---|---|
| R1 | 01-generic-semantic-core | Original request asks for flexible driver usable beyond agents and searchbars. | Generic ranker tests. |
| R2 | 01-generic-semantic-core | Original request asks for more generic thinking. | Generic classifier tests. |
| R3 | 02-agent-completion-adapter-and-guards | Existing sandbox must remain useful. | Existing tests and CLI benchmark. |
| R4 | 03-tests-docs-and-readiness | User expects fallback/double check, not source of truth. | README integration notes. |
| R5 | 02-agent-completion-adapter-and-guards | Prior analysis found hard-negative false completion. | New hard-negative unit tests and benchmark rows. |
| R6 | 01-generic-semantic-core | Future CanDoItAll and searchbar reuse. | Generic APIs use `IAgentTextEmbeddingGenerator`. |
| R7 | 03-tests-docs-and-readiness | User explicitly requested bundle workflow. | Bundle validator and execution report. |

## Raw Note Closure

| Raw Note | Status | Closure Path |
|---|---|---|
| Use as fallback or double check, not source of truth. | Closed | R4 documented in README intended-role and integration notes. |
| Smaller local Ollama-hosted models could benefit. | Closed | R4 documented as fallback/double-check support for smaller/local models. |
| Tune it first in separated repo sandbox. | Closed | R5 covered by unit tests, CLI classify proof, and 111-case benchmark. |
| Make it more generic and flexible. | Closed | R1/R2 implemented through reusable ranking and enum classification APIs. |

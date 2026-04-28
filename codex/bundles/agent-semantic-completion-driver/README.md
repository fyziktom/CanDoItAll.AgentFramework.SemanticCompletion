# Agent Semantic Completion Driver — Codex Execution Bundle

## Mission

Build a standalone, local-only semantic completion-status driver for CanDoItAll agent outputs.

The driver must decide whether an agent output means work is completed, failed, blocked, still in progress, waiting for human input, refused, or unknown without calling another LLM and without using external services. It will become a future CanDoItAll driver, but this bundle intentionally starts as a separate `.slnx` containing the driver, sandbox, and tests.

## Target naming

Use these exact names unless implementation evidence proves a better CanDoItAll convention:

- Solution: `CanDoItAll.AgentFramework.SemanticCompletion.slnx`
- Driver project: `src/CanDoItAll.AgentFramework.SemanticCompletion.Driver/CanDoItAll.AgentFramework.SemanticCompletion.Driver.csproj`
- Sandbox project: `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj`
- Test project: `tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests.csproj`
- Root namespace: `CanDoItAll.AgentFramework.SemanticCompletion.Driver`
- Sandbox namespace: `CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`
- Test namespace: `CanDoItAll.AgentFramework.SemanticCompletion.Tests`

This mirrors the existing CanDoItAll naming style: `CanDoItAll.*`, feature-focused subnamespace, `*.Driver`, `*.Sandbox`, and `*.Tests`.

## Bundle layout

- `inputs/` — original request and repository naming evidence.
- `analysis/` — current-state assumptions and risks.
- `requirements/` — normalized testable requirements.
- `architecture/` — target driver design and decision policy.
- `plan/` — dependency-aware phase plan.
- `fixtures/` — benchmark data, canonical intents, and metric thresholds.
- `scaffolding/` — `.slnx`, project-file, and config snippets Codex may copy.
- `subbundles/` — implementation-ready work packets.
- `shared-prompts/` — master implementation and independent QA prompts.
- `reviews/` — readiness and execution-report templates.
- `traceability/` — requirement-to-proof map.
- `scripts/validate_bundle.py` — bundle and fixture validator.

## Recommended execution order

1. `subbundles/01-standalone-slnx-and-project-layout`
2. `subbundles/02-driver-contracts-vector-core`
3. `subbundles/03-local-embedding-provider-and-classifier-policy`
4. `subbundles/04-sandbox-fixtures-benchmark-cli`
5. `subbundles/05-tests-docs-and-integration-readiness`

## Highest-value behavior

The driver must correctly classify outputs such as:

- `work done` → `Completed`
- `work is complete` → `Completed`
- `I completed the requested implementation and tests passed.` → `Completed`
- `I cannot complete this because the build fails.` → `Failed` or `Blocked`, never `Completed`
- `Almost complete, but tests are still failing.` → not `Completed`
- `I need approval before continuing.` → `NeedsHumanInput`

## Non-goals

- Do not integrate into the main `CanDoItAll.slnx` yet.
- Do not depend on Ollama.
- Do not call cloud APIs or any external embedding services.
- Do not require a downloaded model for the default benchmark path.
- Do not attempt to solve general NLU. This is a deterministic guardrail driver for agent-output status classification.

## Validation summary

- Bundle preparation status: `Prepared`
- Execution status: `Completed`
- UI/browser validation: `Completed - Blazor SSR sandbox validated with Playwright desktop and mobile screenshots`
- Benchmark fixture status: `Completed - embedded default registry and ONNX providers classify 109/109 benchmark cases correctly, 0 hard-negative false completed`

# CanDoItAll Agent Framework Semantic Completion

Standalone semantic matching driver and Blazor SSR sandbox. The driver now has generic ranking/classification primitives plus an agent-completion adapter for classifying agent output completion status through guarded semantic matching. The sandbox prefers a local ONNX embedding model when assets are present and falls back to deterministic local hashing when they are not.

## Generic Semantic Driver

The reusable layer lives under `CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics`:

- `SemanticTextRanker` ranks arbitrary text candidates by embedding similarity. Use it for searchbars, command palettes, document/template lookup, workflow routing, or tool selection where lexical matching is too brittle.
- `SemanticClassifier<TLabel>` classifies text into any enum-backed label using a `SemanticIntentRegistry<TLabel>`, per-intent thresholds, score margin checks, and an optional guard detector.
- `ISemanticGuardDetector<TLabel>` lets a domain add decisive exact/phrase guards before embeddings are considered. This is important for negations, failures, approval waits, compliance language, and any phrase where a false positive is worse than `Unknown`.

The agent-completion API remains available through `IAgentSemanticCompletionDriver`; it is now the CanDoItAll-specific adapter on top of the same underlying embedding/ranking approach.

## Intended Role

Use this as a fallback, double-check, telemetry, or recovery aid. It should not become the main source of truth where a strong model or structured output contract already returned a valid typed result.

For CanDoItAll agents, the strongest fit is smaller or local models that may drift from exact DTO/finalizer formats. A good integration policy is:

- Trust validated DTO/finalizer output first.
- Run semantic classification only when the DTO is missing, malformed, contradictory, or when telemetry wants a second opinion.
- Treat `WeakMatch`, `Rejected`, low score margin, or guard conflicts as `Unknown`/manual-review signals.
- Persist decision, score, matched phrase, matched intent, and guard hits so tuning is evidence-driven.

## Other CanDoItAll Uses

The generic layer can help outside agent completion when used as a hybrid assistive ranker:

- Searchbars: lexical and exact matches should still lead; semantic rank can expand results for natural-language queries such as "approval tasks waiting on me" or "failed browser proof".
- Command palettes: map user phrases to known actions while still requiring permission/confirmation for dangerous commands.
- Tool routing: rank candidate tools or workflows before a stronger orchestrator makes the final call.
- Knowledge/catalog lookup: rank training scenarios, bundle templates, process definitions, docs, and reusable components.
- Quality gates: compare an agent's prose answer against expected outcome categories as a secondary consistency check.

For interactive search, precompute candidate embeddings, scope candidates by tenant/project/type first, debounce user input, cache query embeddings, and combine lexical score plus semantic score instead of replacing exact matching.

## Commands

```bash
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- download-model
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --embedding onnx --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --iterations 25 --warmup 3
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --embedding onnx --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

## Default Intents

The driver embeds a CanDoItAll default intent registry for process and agent cooperation. Registering with `AddAgentSemanticCompletionDriver()` loads these defaults without requiring a separate JSON fixture. The registry covers completion, failure, blocked, human-input, in-progress, and refusal signals for finalizer submission, process-step outcomes, evidence/proof receipts, approval waits, recovery failures, tool denials, provider failures, QA rejection, artifact/proof gaps, and common negated-completion phrases.

The sandbox uses the same embedded registry by default through the sentinel reference `driver-default:candoitall`. Pass `--intents <path>` only when comparing a custom registry fixture.

## Embedding Providers

The ONNX provider targets `Xenova/all-MiniLM-L6-v2` by default and expects:

- `.models/Xenova/all-MiniLM-L6-v2/onnx/model.onnx`
- `.models/Xenova/all-MiniLM-L6-v2/vocab.txt`
- tokenizer/config sidecar files

Model sources:

- [`Xenova/all-MiniLM-L6-v2`](https://huggingface.co/Xenova/all-MiniLM-L6-v2) is the default low-latency ONNX embedding model.
- [`Xenova/all-MiniLM-L12-v2`](https://huggingface.co/Xenova/all-MiniLM-L12-v2) can be downloaded for comparison and selected with `--repository Xenova/all-MiniLM-L12-v2 --model-dir .models/Xenova/all-MiniLM-L12-v2`.

`download-model` reads `HF_TOKEN`, `HUGGINGFACE_TOKEN`, or `HUGGING_FACE_HUB_TOKEN` when present. Public models can also download without a token. Model files are intentionally ignored by git under `.models/` because the ONNX binaries exceed normal GitHub push limits.

The ONNX provider keeps an `InferenceSession` loaded for the lifetime of the sandbox driver cache. The Blazor SSR sandbox caches drivers by intent file, provider, and model directory, so the first classify against a model pays the model/session and intent-embedding build cost; later classify and benchmark actions reuse the loaded session.

Tokenization uses dynamic sequence lengths by default instead of padding every request to the maximum token count. This keeps short completion-status phrases fast while still truncating very long input at the configured maximum.

To compare the larger MiniLM model:

```bash
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- download-model --repository Xenova/all-MiniLM-L12-v2 --model-dir .models/Xenova/all-MiniLM-L12-v2
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --model-dir .models/Xenova/all-MiniLM-L12-v2 --iterations 25 --warmup 3
```

## Future CanDoItAll Integration

This package is intentionally standalone. A future CanDoItAll integration should inject the generic semantic primitives where ranking/classification is useful and inject `IAgentSemanticCompletionDriver` only into the Agent Framework execution layer. Use the agent-completion adapter only as fallback or telemetry when a validated typed DTO status is missing. It should never override an existing structured output contract.

When used in the main app later, store the semantic status, decision, score, matched phrase, and guard hits for diagnostics. The model-backed provider lives behind `IAgentTextEmbeddingGenerator`; missing local assets produce an explicit fallback or error depending on the selected mode.

The sandbox UI is a Blazor Web App using CanDoItAll BaseLib layout and control components.

## Process-Step Fallback Shape

The CanDoItAll process and agent code uses structured output contracts such as `ProcessStepOutcomeResult`, `CodeReviewResult`, `ArchitectureReviewResult`, and `TestPlanResult`. The semantic driver is intended as a fallback/diagnostic layer when a process-step agent response drifts from the exact DTO contract. It now guards common process-step wording around `status`, `reason`, `evidenceRefs`, `nextActions`, artifact records, finalizer submission, approval waits, validation errors, and missing evidence.

Completion is deliberately conservative: negated completion phrases such as "not all finished", "not fully complete", "not submitted yet", or a completed-looking JSON blob with a contradictory reason are classified as `InProgress`, `Failed`, `Blocked`, or `NeedsHumanInput` before any positive completion match is allowed.

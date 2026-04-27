# Codex Master Prompt — Agent Semantic Completion Driver

You are implementing a standalone local-only semantic completion-status driver for CanDoItAll.

Read these files first:

- `README.md`
- `inputs/01-naming-conventions-and-source-evidence.md`
- `requirements/01-normalized-requirements.md`
- `architecture/01-target-solution.md`
- `architecture/02-target-file-layout.md`
- `plan/01-phase-plan.md`
- all `subbundles/*/README.md`
- `fixtures/agent-semantic-completion-intents.json`
- `fixtures/agent-semantic-completion-benchmark.jsonl`
- `fixtures/benchmark-thresholds.json`

## Primary mission

Create a standalone `.slnx` that contains:

1. a reusable driver project named `CanDoItAll.AgentFramework.SemanticCompletion.Driver`,
2. a console sandbox named `CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`,
3. a test project named `CanDoItAll.AgentFramework.SemanticCompletion.Tests`,
4. prepared sandbox data and a benchmark command proving classification quality.

## Hard constraints

- Do not integrate into the main `CanDoItAll.slnx` in this bundle.
- Do not call external services.
- Do not assume Ollama exists.
- Do not call another LLM.
- Do not silently download model files.
- Default runtime must work on CPU with no model assets.
- Use typed enums and records for machine decisions.
- Source-code comments must be in English only.
- Prefer small, explicit, strongly typed code over clever abstractions.
- Do not claim tests pass unless you ran them.

## Required implementation details

### A. Standalone solution

Create:

- `CanDoItAll.AgentFramework.SemanticCompletion.slnx`
- `global.json` using the current repo SDK convention if available
- `Directory.Build.props` with nullable and implicit usings enabled
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Driver`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`
- `tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests`

Use the XML `.slnx` style shown in `scaffolding/CanDoItAll.AgentFramework.SemanticCompletion.slnx`.

### B. Driver contracts

Implement:

- `AgentSemanticCompletionStatus`
- `AgentSemanticCompletionDecision`
- `AgentSemanticCompletionRequest`
- `AgentSemanticCompletionResult`
- `AgentSemanticCompletionMatch`
- `IAgentSemanticCompletionDriver`
- `IAgentTextEmbeddingGenerator`
- `AgentTextEmbedding`
- classifier options and DI registration

### C. Vector core

Implement CPU-only vector helpers:

- cosine similarity over `ReadOnlySpan<float>`
- L2 normalization
- normalized-vector dot product
- explicit handling for zero vectors and length mismatches

### D. Default local embedding provider

Implement deterministic local vector generation:

- text normalization,
- tokenization,
- optional phrase expansion based on the loaded intent registry,
- hashed token features,
- hashed character n-gram features,
- L2 normalization.

This is the default provider for benchmark and tests. Do not require ONNX/model assets for this bundle.

### E. Conservative classifier

Implement decision order:

1. Empty text → `Unknown` / `Rejected`.
2. Valid structured status if present → typed result.
3. Failure/blocking/refusal/human-input guards.
4. Completion-negation guard.
5. Vector similarity against canonical intent phrases.
6. Threshold and margin policy.
7. Weak/unknown fallback.

False `Completed` is the most important failure to prevent.

### F. Sandbox CLI

Implement:

```bash
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox -- classify --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox -- benchmark --dataset <jsonl> --intents <json> --thresholds <json>
```

The benchmark must print:

- total cases,
- accuracy,
- macro precision/recall/F1,
- per-status metrics,
- confusion matrix,
- hard-negative false-completed count,
- pass/fail against thresholds.

It should also support optional report output:

```bash
--json-report artifacts/semantic-completion-benchmark.json
--markdown-report artifacts/semantic-completion-benchmark.md
```

### G. Tests

Add tests for:

- vector math,
- intent fixture parsing,
- empty/unknown output,
- `work done` and `work is complete` classification,
- hard negatives such as `not complete`, `cannot complete`, and `almost complete`,
- failure/blocking/refusal guard precedence,
- benchmark metrics,
- benchmark threshold gate.

## Required commands

Run and record:

```bash
dotnet --info
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

## Final response format

When done, provide:

1. Files changed.
2. Exact implementation summary.
3. Benchmark metrics.
4. Tests added.
5. Commands run with pass/fail results.
6. Anything not completed and why.

Do not say `done` if benchmark gates or tests did not pass.

# Validation Report

## Environment

- Date: 2026-04-28
- SDK: .NET SDK 10.0.202
- Runtime: Microsoft.NETCore.App 10.0.6
- OS: Windows 10.0.26100 win-x64
- UI/browser validation: Passed for Blazor SSR sandbox with Playwright at desktop and mobile widths.
- ONNX models validated: `Xenova/all-MiniLM-L12-v2` and `Xenova/all-MiniLM-L6-v2` from local `.models/` assets.

## Commands

| Command | Result | Evidence |
|---|---|---|
| `dotnet --info` | Passed | SDK 10.0.202, MSBuild 18.3.3, `global.json` at repository root. |
| `dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx` | Passed | Driver, sandbox, and test projects restored after final test-package update. |
| `dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore` | Passed | 0 warnings, 0 errors. |
| `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release` | Passed | 46 passed, 0 failed, 0 skipped after generic semantic APIs and new hard negatives. |
| `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- download-model` | Passed | Verified 5 Hugging Face model/tokenizer files for default `Xenova/all-MiniLM-L6-v2`. Public download worked; no `HF_TOKEN` variable was visible to the shell. |
| `dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --embedding onnx --text "work is complete"` | Passed | Returned `Status: Completed`, `Decision: Accepted`, provider `onnx:Xenova/all-MiniLM-L6-v2`. |
| `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --filter "FullyQualifiedName~Semantics"` | Passed | 2 generic semantic API tests passed, covering reusable text ranking and enum classification. |
| `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --filter "FullyQualifiedName~AgentSemanticCompletionClassifierTests"` | Passed | 25 agent-completion classifier tests passed, including hard negatives for failing tests and waiting-for-review. |
| `dotnet run --configuration Release --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "Implementation is complete but tests are still failing."` | Passed | Returned `Status: Failed`, `Decision: Accepted`, guard `failure:still failing`. |
| `dotnet run --configuration Release --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "Implementation done; waiting for review."` | Passed | Returned `Status: NeedsHumanInput`, `Decision: Accepted`, guard `needs_human_input:waiting for review`. |
| `dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json` | Passed | Default sandbox path used embedded `driver-default:candoitall` registry and L6 provider; 111/111 correct, all gates passed, hard-negative false completed = 0. |
| `dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --embedding onnx --model-dir .models/Xenova/all-MiniLM-L12-v2 --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json` | Passed | L12 provider with embedded default registry returned 111/111 correct, all gates passed, hard-negative false completed = 0. |
| `dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "work is not all finished"` | Passed | Default sandbox path returned `Status: InProgress`, `Decision: Accepted`, provider `onnx:Xenova/all-MiniLM-L6-v2`, guard `completion_negation_or_progress:not all finished`. |
| `python codex/bundles/generic-semantic-driver/scripts/validate_bundle.py --stage completed` | Passed | Generic semantic driver bundle closed with all subbundle gates and raw-note closure rows completed. |
| `dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --model-dir .models/Xenova/all-MiniLM-L12-v2 --iterations 25 --warmup 3` | Passed | Initial driver build/classify 8,042 ms; warm classify avg 70.5 ms, p50 68.2 ms, p95 100.2 ms. |
| `dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --model-dir .models/Xenova/all-MiniLM-L6-v2 --iterations 25 --warmup 3` | Passed | Initial driver build/classify 4,490 ms; warm classify avg 43.6 ms, p50 38.2 ms, p95 117.3 ms. |
| Blazor SSR sandbox Playwright validation | Passed | Route `/`, desktop and 390px mobile screenshots captured; classify and benchmark buttons exercised; browser console had 0 errors and 0 warnings after launch profile fix. |

## Benchmark Summary

| Metric | Value |
|---|---:|
| Total cases | 111 |
| Accuracy | 100.00% |
| Macro precision | 100.00% |
| Macro recall | 100.00% |
| Macro F1 | 100.00% |
| Completed precision | 100.00% |
| Completed recall | 100.00% |
| Hard-negative false completed | 0 |

Proof artifacts:

- `codex/bundles/agent-semantic-completion-driver/proof/benchmark-onnx.md`
- `codex/bundles/agent-semantic-completion-driver/proof/benchmark-expanded-l6.md`
- `codex/bundles/agent-semantic-completion-driver/proof/benchmark-expanded-l12.md`
- `codex/bundles/agent-semantic-completion-driver/proof/latency-model-comparison.md`
- `codex/bundles/agent-semantic-completion-driver/proof/candoitall-process-input-analysis.md`
- `codex/bundles/agent-semantic-completion-driver/proof/semantic-driver-gap-analysis.md`
- `codex/bundles/generic-semantic-driver/proof/semantic-generalization-proof.md`
- `codex/bundles/agent-semantic-completion-driver/proof/semantic-sandbox-home.png`
- `codex/bundles/agent-semantic-completion-driver/proof/semantic-sandbox-benchmark.png`
- `codex/bundles/agent-semantic-completion-driver/proof/semantic-sandbox-mobile.png`

## Integration Notes

- Generic APIs are available under `CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics` for reusable text ranking and enum-backed classification.
- Register the standalone driver through `AddAgentSemanticCompletionDriver()` to load the embedded CanDoItAll default registry, or pass a custom `AgentSemanticCompletionIntentRegistry` for experiments.
- Use `IAgentSemanticCompletionDriver` only as fallback or telemetry when typed structured output is missing.
- Never allow this semantic fallback to override a validated structured DTO status.
- Persist score, matched phrase, matched intent key, and guard hits for diagnostics.
- For searchbars and catalogs, use `SemanticTextRanker` as a hybrid rank signal after exact/lexical filtering; precompute candidate embeddings and keep project/type/permission filters outside semantic ranking.
- The default sandbox intent reference is `driver-default:candoitall`; custom fixtures remain available through `--intents <path>`.
- The default sandbox mode uses local `Xenova/all-MiniLM-L6-v2` ONNX assets when present and deterministic local hashing as fallback.
- Local ONNX assets live under ignored `.models/`; use `download-model` to restore `Xenova/all-MiniLM-L6-v2` or `Xenova/all-MiniLM-L12-v2` after cloning.
- The Blazor SSR sandbox keeps the ONNX session and precomputed intent embeddings cached by intent file, provider, and model directory.
- The ONNX provider uses dynamic sequence lengths by default; short status phrases are not padded to the maximum token count.
- Classification and benchmarking do not call remote services. The `download-model` command uses Hugging Face only to fetch local model assets and reads `HF_TOKEN`-style environment variables when available.

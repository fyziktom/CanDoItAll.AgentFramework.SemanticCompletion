# ONNX Latency Comparison

Date: 2026-04-27

## Baseline Before Optimization

Measured with the committed Blazor/CLI implementation before driver caching and dynamic token lengths.

| Model | Single classify process run | 72-case benchmark process run |
|---|---:|---:|
| `Xenova/all-MiniLM-L12-v2` | 71,566-80,624 ms | 81,327-85,965 ms |
| `Xenova/all-MiniLM-L6-v2` | 44,147-45,926 ms | 48,860-48,909 ms |

Findings:

- The Blazor sandbox created and disposed a new driver for every classify/benchmark action.
- Every new driver created a new ONNX `InferenceSession`.
- Intent phrase embeddings were recomputed for every request.
- ONNX tensors were padded to 256 tokens even for short completion-status phrases.

## Optimized Measurement

Command shape:

```bash
dotnet run --configuration Release --no-build --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --model-dir <model-dir> --iterations 25 --warmup 3
```

| Model | Initial classify including driver build | Warm avg | Warm p50 | Warm p95 |
|---|---:|---:|---:|---:|
| `Xenova/all-MiniLM-L12-v2` | 8,042 ms | 70.5 ms | 68.2 ms | 100.2 ms |
| `Xenova/all-MiniLM-L6-v2` | 4,490 ms | 43.6 ms | 38.2 ms | 117.3 ms |

Full benchmark command after optimization:

| Model | 72-case process elapsed | Accuracy | Macro F1 | Hard-negative false completed |
|---|---:|---:|---:|---:|
| `Xenova/all-MiniLM-L12-v2` | 20,241 ms | 100.00% | 100.00% | 0 |
| `Xenova/all-MiniLM-L6-v2` | 17,179 ms | 100.00% | 100.00% | 0 |

Expanded 109-case process-step benchmark after negation and process-output guard additions:

| Model | 109-case process elapsed | Accuracy | Macro F1 | Hard-negative false completed |
|---|---:|---:|---:|---:|
| `Xenova/all-MiniLM-L6-v2` | 18,444 ms | 100.00% | 100.00% | 0 |
| `Xenova/all-MiniLM-L12-v2` | 19,945 ms | 100.00% | 100.00% | 0 |

## Conclusion

The primary slowdown was lifecycle and tensor shape, not just model size. Keeping the driver/session loaded and using dynamic sequence lengths moved warm request latency from request-scale model rebuilds to single-inference timings. `all-MiniLM-L6-v2` is still faster and should be preferred for the sandbox/default latency profile if the current fixture quality remains representative.

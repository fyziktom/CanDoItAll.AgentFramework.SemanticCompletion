# Risks And Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| False `Completed` on text like `not complete` | Workflow may advance incorrectly | Rule-based negative guards run before embedding similarity. Benchmark hard negatives must pass. |
| Deterministic hash vectors are less semantic than transformer embeddings | Some paraphrases may be missed | Keep unknown/weak match outcome and make benchmark explicit. Add ONNX provider later behind the same interface. |
| Thresholds are overfit to fixture data | Production confidence unreliable | Sandbox includes threshold sweep and confusion matrix. Require evidence before changing thresholds. |
| External dependencies slow or break local startup | Driver becomes unsuitable for fallback | No default external services or model downloads. Optional providers must fail explicitly when assets are missing. |
| Magic strings leak into machine decisions | Maintenance and correctness degrade | Use enums, typed options, typed fixture models, and constants for intent keys. |
| Benchmark hides class imbalance | Completed looks good but failures are poor | Compute macro precision/recall/F1 and per-class metrics, not only accuracy. |

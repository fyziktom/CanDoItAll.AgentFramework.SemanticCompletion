# Requirement Traceability

| Requirement | Owning subbundle | Primary proof |
|---|---|---|
| R01 Standalone solution and naming | 01 | `.slnx`, project paths, build output |
| R02 Local-only default runtime | 03 | code inspection, no HTTP/cloud/Ollama dependencies, benchmark command |
| R03 Typed driver contracts | 02 | contract files, compile proof, tests |
| R04 Efficient vector operations | 02 | vector tests, benchmark runtime output |
| R05 Conservative classification policy | 03 | guardrail tests, hard-negative benchmark rows |
| R06 Prepared sandbox data | 04 | bundled JSON/JSONL fixtures, fixture tests |
| R07 Benchmark CLI and metrics | 04 | benchmark report, non-zero gate behavior test |
| R08 Tests and closure proof | 05 | `dotnet test`, `VALIDATION_REPORT.md` |
| R09 Future integration readiness | 03, 05 | DI registration, API documentation, integration notes |

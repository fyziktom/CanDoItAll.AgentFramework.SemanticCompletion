# Validation report

Status: publishing-preparation gate passed on 2026-07-26.

## Environment

- Repository SDK pin: `10.0.200`, `latestPatch`, prerelease disabled
- Resolved SDK: `10.0.201`
- Configuration: `Release`
- Proof package version: `0.0.0-local.7`

## Repository gate

The following release-shaped command passed:

```powershell
.\tools\validation\Test-Repository.ps1 `
  -Version 0.0.0-local.7 `
  -OutputDirectory artifacts/validation/packages/0.0.0-local.7 `
  -NoRestore
```

Evidence:

- Release build: 0 warnings, 0 errors
- Tests: 81 passed, 0 failed, 0 skipped
- Driver nupkg and snupkg created
- Onnx nupkg and snupkg created
- Exact package IDs and version verified from every nuspec
- Package project URL and source-repository metadata verified
- Root package README, repository license, and corporate icon bytes verified
- Expected net10.0 assembly, XML documentation, and symbol PDB verified
- Driver contains no Onnx/provider payload and has no ONNX Runtime dependency
- Onnx depends on the exact proof-version Driver and on Microsoft.ML.OnnxRuntime
- No unexpected or stale nupkg/snupkg artifacts accepted

Restore had already passed for Driver, Onnx, Sandbox, and tests through the
repository-owned `NuGet.config`, including released
`CanDoItAll.Components.BaseLib` version `0.1.15`.

## Tooling and safety checks

- All four repository PowerShell entry points parse successfully.
- Build, publish, and repository entry points honor `-WhatIf`.
- Repository validation executes a credential-free publish preview and proves that it
  creates no output directory.
- Relative Markdown links in maintained repository and package documentation resolve.
- Credential-bearing absolute source URLs with user information, queries, or fragments
  are rejected.
- A synthetic partial publish proved that a successful Driver receipt is emitted before
  a later Onnx failure, the terminating error identifies prior success, and the recovery
  command uses `-NoBuild -SkipDuplicate`.
- `-SkipDuplicate` success uses the neutral `PushSucceededOrSkipped` receipt status.

Synthetic negative package fixtures rejected:

- stale Onnx-to-Driver dependency lower bound;
- corrupt, missing, and stale symbol packages;
- missing primary assembly payload;
- bundled provider assembly in Driver.

## Architecture review

The final CodeAnalytics snapshot is `snap-20260726204044-987c3e7d`.

- Four projects were loaded with no workspace diagnostics or blocking errors.
- The Driver has no project reference to the optional provider package.
- Onnx depends on Driver; Sandbox and tests depend on both.
- No project, namespace, module, or type dependency cycles were detected.
- The remaining 17 findings are informational type-size heuristics; there are no
  warning- or error-severity architecture findings.
- Architecture decisions, rejected alternatives, public API policy, and acceptance
  evidence are recorded in `docs/architecture/semantic-completion-boundaries.md`.

## Semantic quality gate

The Release-built CLI benchmark ran against the prepared local-hashing fixture:

- 111 cases;
- 100.00% accuracy and macro F1;
- 100.00% Completed precision and recall;
- 0 hard-negative false-completed classifications;
- all per-status precision, recall, and F1 metrics at 100.00%.

## Live Sandbox proof

The final Sandbox revision was browser-verified at `http://127.0.0.1:5127/`.

- Desktop classifier returned `Completed` / `Accepted` for a representative completion.
- SideMenu selection, URL, heading, and page title stayed synchronized when switching
  between `/` and `/benchmark`.
- The browser benchmark rendered all seven status rows and the 111-case results.
- The BaseLib SideMenu changed to its mobile top-menu form at 480 pixels; opening it and
  selecting Classifier closed the menu and changed the route correctly.
- Desktop and mobile checks had no horizontal overflow and no current-page console
  errors.
- The managed Sandbox process was intentionally left running for manual testing.

## SharedInfo compatibility

The current `CanDoItAll.SharedInfo` validator passed with zero failures. Its NuGet
orchestrator recognizes this repository's canonical adapter and returns `Preview` with
the exact proof version under `-WhatIf -FailOnMissing`.

The corporate package icon is the approved 256x256 PNG with SHA-256
`02B338424A63193ECE3E25BC7E15A1E8F382E3E64C6DF80D24279C0C0FDA130E`.

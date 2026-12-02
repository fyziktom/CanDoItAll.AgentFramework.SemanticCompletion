# Release validation

## December 2026 release candidate

The repository gate restores, builds, tests, and packs the Driver and Onnx
projects for .NET 10. It verifies the package README and icon bytes, MIT
license expression, repository metadata, assembly, XML documentation, and
portable symbols. It checks the provider-to-Driver version dependency.
The Sandbox builds with the Components revision pinned under `vendor/`.

Run the gate from the repository root with the SDK selected by
[`global.json`](../global.json):

```powershell
git submodule update --init
./tools/validation/Test-Repository.ps1 -Version 0.1.19
```

The [CI workflow](../.github/workflows/ci.yml) repeats the gate with isolated
prerelease versions and uploads both pairs of package and symbols archives.

## July 2026 validation record

The following results were recorded on 2026-07-26 using SDK 10.0.201,
BaseLib 0.1.15 and package version `0.0.0-local.7`. They identify the
scenarios covered by the original publishing review.

### Tooling and safety checks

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

### Architecture review

The final CodeAnalytics snapshot is `snap-20260726204044-987c3e7d`.

- Four projects were loaded with no workspace diagnostics or blocking errors.
- The Driver has no project reference to the optional provider package.
- Onnx depends on Driver; Sandbox and tests depend on both.
- No project, namespace, module, or type dependency cycles were detected.
- The remaining 17 findings are informational type-size heuristics; there are no
  warning- or error-severity architecture findings.
- Architecture decisions, rejected alternatives, public API policy, and acceptance
  evidence are recorded in `docs/architecture/semantic-completion-boundaries.md`.

### Semantic quality gate

The Release-built CLI benchmark ran against the prepared local-hashing fixture:

- 111 cases;
- 100.00% accuracy and macro F1;
- 100.00% Completed precision and recall;
- 0 hard-negative false-completed classifications;
- all per-status precision, recall, and F1 metrics at 100.00%.

### Live Sandbox proof

The final Sandbox revision was browser-verified at `http://127.0.0.1:5127/`.

- Desktop classifier returned `Completed` / `Accepted` for a representative completion.
- SideMenu selection, URL, heading, and page title stayed synchronized when switching
  between `/` and `/benchmark`.
- The browser benchmark rendered all seven status rows and the 111-case results.
- The BaseLib SideMenu changed to its mobile top-menu form at 480 pixels; opening it and
  selecting Classifier closed the menu and changed the route correctly.
- Desktop and mobile checks had no horizontal overflow and no current-page console
  errors.

### SharedInfo compatibility

The `CanDoItAll.SharedInfo` validator passed with zero failures. Its NuGet
orchestrator recognizes this repository's canonical adapter and returns `Preview` with
the exact proof version under `-WhatIf -FailOnMissing`.

The corporate package icon is the approved 256x256 PNG with SHA-256
`02B338424A63193ECE3E25BC7E15A1E8F382E3E64C6DF80D24279C0C0FDA130E`.

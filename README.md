# CanDoItAll Agent Framework Semantic Completion

[![CI](https://github.com/fyziktom/CanDoItAll.AgentFramework.SemanticCompletion/actions/workflows/ci.yml/badge.svg?branch=main&event=push)](https://github.com/fyziktom/CanDoItAll.AgentFramework.SemanticCompletion/actions/workflows/ci.yml)
[![Driver version](https://img.shields.io/nuget/v/CanDoItAll.AgentFramework.SemanticCompletion.Driver.svg?logo=nuget&label=Driver)](https://www.nuget.org/packages/CanDoItAll.AgentFramework.SemanticCompletion.Driver)
[![Driver downloads](https://img.shields.io/nuget/dt/CanDoItAll.AgentFramework.SemanticCompletion.Driver.svg?logo=nuget&label=Driver%20downloads)](https://www.nuget.org/packages/CanDoItAll.AgentFramework.SemanticCompletion.Driver)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License](https://img.shields.io/badge/license-MIT--derived%20with%20website%20link-blue.svg)](LICENSE)

Semantic ranking and guarded classification for agent-completion signals and other
enum-backed intent catalogs, with a lightweight core Driver and an optional local ONNX
embedding provider.

## Ownership

This repository owns:

- generic semantic text ranking and enum-backed classification;
- CanDoItAll agent-completion contracts, guards, metrics, and dependency injection;
- deterministic local embeddings in the lightweight Driver package;
- the optional ONNX embedding provider, tokenizer, and explicit model acquisition;
- the Sandbox, benchmark fixtures, tests, and package/release validation.

This repository does not own:

- the Agent Framework's structured DTO/finalizer contracts;
- CanDoItAll BaseLib components, which are consumed from NuGet;
- hosted model repositories or third-party ONNX Runtime behavior;
- application-specific authorization, tenancy, or persistence policy.

## Projects And Packages

| Project or package | Purpose |
|---|---|
| [`CanDoItAll.AgentFramework.SemanticCompletion.Driver`](https://www.nuget.org/packages/CanDoItAll.AgentFramework.SemanticCompletion.Driver) | Public semantic contracts, ranking/classification policy, agent adapter, deterministic local embeddings, guards, metrics, and DI. It does not depend on ONNX Runtime. |
| [`CanDoItAll.AgentFramework.SemanticCompletion.Onnx`](https://www.nuget.org/packages/CanDoItAll.AgentFramework.SemanticCompletion.Onnx) | Optional ONNX Runtime embedding generator, WordPiece tokenizer, and explicit Hugging Face model acquisition. |
| `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox` | Blazor SSR and CLI host for interactive classification, benchmarks, and provider comparison; not published as a package. |
| `tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests` | Behavioral, architecture, DI, benchmark, and package-boundary proof. |

The supported dependency direction is:

```text
Driver <- Onnx
   ^        ^
   |        |
   +---- Sandbox ---- BaseLib (NuGet)
```

## Intended Role

Semantic completion is a fallback, double-check, telemetry, or recovery aid. It must not
replace a validated structured output contract.

For CanDoItAll agents:

1. Trust a valid typed DTO or finalizer result first.
2. Classify prose only when structured output is missing, malformed, contradictory, or
   when telemetry needs a second opinion.
3. Treat weak matches, rejected margins, low confidence, or guard conflicts as
   `Unknown` or manual-review signals.
4. Persist the decision, score, matched phrase, intent, provider, and guard hits so
   tuning remains evidence-driven.

## Generic Semantic Driver

The reusable API under
`CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics` includes:

- `SemanticTextRanker`, which ranks arbitrary candidates by embedding similarity;
- `SemanticClassifier<TLabel>`, which classifies into enum-backed labels using immutable
  intent catalogs, thresholds, score margins, and an optional guard detector;
- `ISemanticGuardDetector<TLabel>`, which lets a domain run decisive exact or phrase
  guards before embedding similarity is considered.

The agent-completion API remains available through
`IAgentSemanticCompletionDriver` as a thin domain adapter over the generic classifier.

Useful applications include hybrid search, command palettes, workflow or tool routing,
knowledge-catalog lookup, and secondary quality gates. Keep exact and lexical matching,
permissions, tenant boundaries, and dangerous-action confirmation outside the semantic
ranker.

## Requirements

- .NET SDK pinned by `global.json`
- NuGet access through the repository-owned `NuGet.config`
- Optional local model storage and network access only when downloading an ONNX model

## Installation

Install the lightweight core:

```powershell
dotnet add package CanDoItAll.AgentFramework.SemanticCompletion.Driver
```

Add ONNX support only when the application needs it:

```powershell
dotnet add package CanDoItAll.AgentFramework.SemanticCompletion.Onnx
```

See each package's NuGet README for its supported registration and configuration surface.

## Build And Test

Run from the repository root:

```powershell
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx --configfile NuGet.config
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
```

The release-shaped gate also builds both packages and inspects their archives:

```powershell
.\tools\validation\Test-Repository.ps1 -Version 0.0.0-local.1
```

## Run The Sandbox And CLI

```powershell
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- download-model
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --embedding onnx --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- latency --embedding onnx --iterations 25 --warmup 3
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --embedding onnx --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

## Default Intents And Providers

The Driver embeds the CanDoItAll default registry for completion, failure, blocked,
human-input, in-progress, and refusal signals. `AddAgentSemanticCompletionDriver()` loads
those defaults without a separate fixture. Custom registries remain supported for
application-specific labels and phrases.

The deterministic local hashing provider is available without native dependencies. The
optional Onnx package targets `Xenova/all-MiniLM-L6-v2` by default and supports explicit
model acquisition. Local model files belong under ignored `.models/`; classification and
benchmarking use local assets and do not call a remote inference service.

The Sandbox caches provider sessions and intent embeddings. ONNX tokenization uses
dynamic sequence lengths so short completion phrases are not padded to the configured
maximum.

## Architecture And Validation

- [Publishing boundaries and architecture decision](docs/architecture/semantic-completion-boundaries.md)
- [Current validation report](docs/validation-report.md)
- [Contributing](CONTRIBUTING.md)
- [Security](SECURITY.md)

The architecture gate requires Driver to remain free of ONNX Runtime, Onnx to implement
the Driver embedding contract, and Sandbox to use the released BaseLib package rather
than a sibling source path.

## Packaging And Release

Build packages without editing project files:

```powershell
.\tools\deployment\nugets\Build-NuGets.ps1 -Version 1.2.3
```

`-Version` is optional for local package builds and is forwarded to restore, build, test,
and pack. When omitted, the repository-owned pre-1.0 baseline is `0.1.0`; publishing
still requires an explicit version. Generated packages are written below
`artifacts/packages` by default.

Publishing is a distinct explicit action. It requires an exact version and explicit
source argument; the API key comes from the caller's secure environment:

```powershell
# Set NUGET_API_KEY through the caller's secure environment or secret store.
$env:NUGET_SOURCE = 'https://api.nuget.org/v3/index.json'
.\tools\deployment\nugets\Publish-NuGets.ps1 -Version 1.2.3 -Source $env:NUGET_SOURCE -WhatIf
.\tools\deployment\nugets\Publish-NuGets.ps1 -Version 1.2.3 -Source $env:NUGET_SOURCE
```

The publish tool builds into a version-specific directory, validates exact package IDs
and versions, verifies README/license/icon bytes and repository metadata, then pushes
only those validated artifacts.

The source must be a named NuGet source or a credential-free absolute URL. URLs containing
user information, query parameters, fragments, or control characters are rejected so
receipts and recovery errors cannot disclose feed credentials. Supply the API key through
`NUGET_API_KEY` or the explicit `-ApiKey` parameter.

NuGet publication is not atomic. The tool emits one receipt after each successful push
and includes all prior successful package IDs in any later terminating error. After a
partial failure, resolve the cause and recover from the already validated artifacts:

```powershell
.\tools\deployment\nugets\Publish-NuGets.ps1 `
  -Version 1.2.3 `
  -Source $env:NUGET_SOURCE `
  -PackageDirectory artifacts/packages/1.2.3 `
  -NoBuild `
  -SkipDuplicate
```

With `-SkipDuplicate`, a successful CLI exit is reported as
`PushSucceededOrSkipped` because NuGet does not distinguish those outcomes to the script.

## License And Contributions

This repository uses the
[MIT-Derived License with CanDoItAll Website Link Requirement](LICENSE). Redistributions
of the software or a substantial portion of it in source or binary form must include at
least one link to [aicandoitall.com](https://aicandoitall.com). One such link satisfies
the added condition for a distribution containing multiple covered CanDoItAll libraries.

Code contributions are limited to partners approved by the maintainer. See
[CONTRIBUTING.md](CONTRIBUTING.md) and contact the `fyziktom` account on LinkedIn before
opening a pull request.

# Contributing

This repository accepts code contributions only from partners who have been explicitly
approved by the maintainer. Unsolicited pull requests are not accepted.

To discuss becoming an approved partner, contact the maintainer on LinkedIn using the
handle `fyziktom`. Please wait for approval before preparing or opening a pull request.

## Development Setup

1. Install the .NET SDK pinned by `global.json`.
2. Restore from the repository-owned `NuGet.config`.
3. Run commands from the repository root.
4. Download an ONNX model only when exercising the optional ONNX provider or Sandbox.

## Validation

```powershell
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx --configfile NuGet.config
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
.\tools\validation\Test-Repository.ps1
```

Package changes must also pass archive validation for both public packages.

## Architecture Rules

- Follow
  [`docs/architecture/semantic-completion-boundaries.md`](docs/architecture/semantic-completion-boundaries.md).
- Driver must remain free of ONNX Runtime and provider implementation dependencies.
- Onnx may depend on Driver; Driver must not depend on Onnx.
- Sandbox consumes `CanDoItAll.Components.BaseLib` from NuGet, not a sibling checkout.
- Keep generated output and local model state out of Git.
- Update documentation when public behavior or package contracts change.

## Pull Requests

- Open a pull request only after partner approval.
- Keep changes focused.
- Add or update tests for behavior changes.
- Describe public API, dependency, and migration effects.
- Include the exact validation commands and results.

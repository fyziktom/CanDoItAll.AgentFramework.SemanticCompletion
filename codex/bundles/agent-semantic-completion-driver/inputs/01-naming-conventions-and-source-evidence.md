# Naming Conventions And Source Evidence

This bundle is based on the repository snapshot supplied with the request.

## Evidence to inspect before implementation

- `.github/copilot-instructions.md`
  - Modern C#.
  - Strong typing.
  - Explicit interfaces and boundaries.
  - Avoid magic strings.
  - Source-code comments in English only.
  - Egyptian braces.
  - Do not claim tests pass unless actually run.
- `global.json`
  - Current repo uses SDK `10.0.200` with `rollForward` set to `latestPatch`.
- `Directory.Build.props`
  - `Nullable` and `ImplicitUsings` are enabled.
  - Default item excludes are centralized.
- `CanDoItAll.slnx`
  - XML `.slnx` format.
  - Projects are grouped under `/src/`, `/tests/`, and `/tools/`.
- `src/Space3D/CanDoItAll.Space3D.Mouse.Driver`
  - Existing example of a standalone feature driver project.
- `src/Space3D/CanDoItAll.Space3D.Mouse.Sandbox`
  - Existing example of a paired feature sandbox project.
- `src/CanDoItAll.AgentFramework.Models/OutputContracts/AgentOutputContracts.cs`
  - Typed CanDoItAll agent-output statuses and DTO conventions.
  - Existing concepts include `ProcessStepOutcomeStatus.Completed`, `Failed`, `Blocked`, `WaitingApproval`, and `Refused`.
- `docs/agent-output-contracts.md`
  - Machine decisions must be typed and validated, not parsed from human markdown.
- `tests/CanDoItAll.Tests.Unit/CanDoItAll.Tests.Unit.csproj`
  - Current test style uses xUnit and `Microsoft.NET.Test.Sdk`.

## Chosen names

The target names intentionally mirror the existing `Space3D` driver/sandbox convention while placing the feature under `AgentFramework`:

- `CanDoItAll.AgentFramework.SemanticCompletion.Driver`
- `CanDoItAll.AgentFramework.SemanticCompletion.Sandbox`
- `CanDoItAll.AgentFramework.SemanticCompletion.Tests`

## Integration intent

The standalone driver must not reference the main application projects in this bundle. Future integration can later adapt the driver to `CanDoItAll.AgentFramework.Core` and existing output-contract validators.

# Subbundle 01 — Standalone `.slnx` And Project Layout

## Scope

Create the standalone solution, driver project, sandbox project, test project, root build props, and minimal README.

## Files to create

- `CanDoItAll.AgentFramework.SemanticCompletion.slnx`
- `global.json`
- `Directory.Build.props`
- `README.md`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Driver/CanDoItAll.AgentFramework.SemanticCompletion.Driver.csproj`
- `src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj`
- `tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests/CanDoItAll.AgentFramework.SemanticCompletion.Tests.csproj`

Use the scaffolding snippets in `scaffolding/`.

## Acceptance criteria

- Project names and namespaces match the bundle.
- `.slnx` groups projects under `/src/` and `/tests/`.
- `dotnet restore` succeeds or exact SDK blocker is recorded.
- Empty/minimal `dotnet build` succeeds before deeper code is added.

## Notes

The standalone solution should not reference the main CanDoItAll projects yet.

# Repository Agent Instructions

## Shared Standards

Follow the reviewed standards in a resolved `CanDoItAll.SharedInfo` clone. This
repository owns its local implementation and any documented exceptions.

Use `$apply-candoitall-shared-standards` when available. It checks an explicit
`CANDOITALL_SHAREDINFO_ROOT` and nearby sibling locations without assuming that
SharedInfo is a child of this repository or that every machine uses the same root.

## Repository Scope

- This repository owns the semantic-completion Driver and optional ONNX provider
  packages, their tests, package validation, and the Sandbox used to exercise them.
- Driver owns contracts and classification policy and must not depend on ONNX Runtime.
  Onnx implements Driver's embedding abstraction; Sandbox consumes BaseLib from the pinned Components submodule.
- Shipping project files must not depend on sibling source checkouts.

## Commands

- Build: `dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release`
- Test: `dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release`
- Validate: `.\tools\validation\Test-Repository.ps1`
- Package: `.\tools\deployment\nugets\Build-NuGets.ps1 -Version <version>`

## Safety

- Keep sibling repositories read-only unless the user explicitly requests a multi-repo
  change.
- Publishing is a separate, explicit action and requires a caller-supplied version,
  package source, and API key.
- Do not commit generated output, model files, local settings, credentials, or runtime
  state.
- Preserve repository-specific changes that are unrelated to the active task.

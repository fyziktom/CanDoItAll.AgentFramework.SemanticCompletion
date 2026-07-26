# Security Policy

## Supported Versions

Security fixes target the latest published version of
`CanDoItAll.AgentFramework.SemanticCompletion.Driver` and
`CanDoItAll.AgentFramework.SemanticCompletion.Onnx`. Consumers should reproduce a report
against the latest version when practical.

## Reporting A Vulnerability

Use
[GitHub private vulnerability reporting](https://github.com/fyziktom/CanDoItAll.AgentFramework.SemanticCompletion/security/advisories/new).
Do not publish exploit details, credentials, model access tokens, private data, or
sensitive proof in a public issue.

Include the affected package or application, version or commit, reproduction steps,
expected impact, and any safe mitigation already tested.

## Scope

Reports may cover the public Driver and Onnx packages, model acquisition, package
integrity, dependency injection, parsing of untrusted completion text, and the Sandbox.
Availability or behavior of third-party model hosts and vulnerabilities already owned by
an upstream dependency should be reported to the appropriate upstream project as well.

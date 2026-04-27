# CanDoItAll Agent Framework Semantic Completion

Standalone local-only driver and sandbox for classifying agent output completion status through deterministic local vector matching.

## Commands

```bash
dotnet restore CanDoItAll.AgentFramework.SemanticCompletion.slnx
dotnet build CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-restore
dotnet test CanDoItAll.AgentFramework.SemanticCompletion.slnx --configuration Release --no-build
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- classify --text "work is complete"
dotnet run --project src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.csproj -- benchmark --dataset src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-benchmark.jsonl --intents src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/agent-semantic-completion-intents.json --thresholds src/CanDoItAll.AgentFramework.SemanticCompletion.Sandbox/Data/benchmark-thresholds.json
```

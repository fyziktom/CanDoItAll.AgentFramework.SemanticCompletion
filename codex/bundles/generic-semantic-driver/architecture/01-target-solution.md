# Target Solution

## Architecture

Introduce a reusable semantic layer inside the existing driver project:

- Generic text candidate ranking for search and catalog-style matching.
- Generic typed classification for enum-labeled domain decisions.
- Existing agent-completion classifier remains a compatibility/domain adapter.
- Domain-specific guard rules stay outside the generic ranker.

## Layering

```mermaid
flowchart TD
    Embeddings["IAgentTextEmbeddingGenerator"]
    Ranker["SemanticTextRanker"]
    Classifier["SemanticClassifier<TLabel>"]
    AgentAdapter["AgentSemanticCompletionClassifier"]
    SearchUsers["Future searchbar/catalog users"]
    RuntimeUsers["Future agent fallback/double-check users"]

    Embeddings --> Ranker
    Ranker --> Classifier
    Classifier --> AgentAdapter
    Ranker --> SearchUsers
    AgentAdapter --> RuntimeUsers
```

## Integration Principle

The generic layer can produce scores, matches, labels, and guard evidence. It must not decide process completion in CanDoItAll. The main app should treat semantic output as one diagnostic signal beside structured DTO validation, finalizer validation, execution logs, proof receipts, and user approvals.

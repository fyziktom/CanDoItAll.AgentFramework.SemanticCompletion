# Original Request

User wants an execution-grade Codex bundle that implements a future CanDoItAll driver for local semantic comparison of AI-agent outputs.

Key request points:

- Agents may write semantically equivalent completion phrases, for example `work done` versus `work is complete`.
- The classification must not be sent to another LLM.
- The implementation should compare vector distances / embeddings.
- It should be efficient and implemented directly in C#.
- It must not assume the user has Ollama.
- It must not rely on external services because speed and offline/local behavior matter.
- It should run on CPU by default and optionally support weak GPUs later.
- It should use CanDoItAll naming conventions.
- It should be created as a standalone `.slnx` containing a driver and sandbox.
- The sandbox must include prepared test data and a relevant benchmark that proves whether classification is correct.

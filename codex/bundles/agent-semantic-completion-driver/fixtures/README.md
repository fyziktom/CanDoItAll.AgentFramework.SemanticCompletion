# Fixtures

## `agent-semantic-completion-intents.json`

Canonical intent registry for the first standalone driver. It includes status intent keys, canonical phrases, positive terms, and guard phrases.

## `agent-semantic-completion-benchmark.jsonl`

Prepared benchmark cases. Each row contains:

- `caseId`
- `expectedStatus`
- `group`
- `isHardNegative`
- `text`
- `notes`

Hard negatives contain completion-like words but must not be accepted as `Completed`.

## `benchmark-thresholds.json`

Benchmark pass/fail thresholds. The most important gate is zero hard-negative false completed cases.

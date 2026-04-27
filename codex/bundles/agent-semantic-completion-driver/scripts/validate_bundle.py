#!/usr/bin/env python3
from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED_FILES = [
    "README.md",
    "manifest.json",
    "requirements/01-normalized-requirements.md",
    "architecture/01-target-solution.md",
    "architecture/02-target-file-layout.md",
    "plan/01-phase-plan.md",
    "shared-prompts/codex-master-prompt.md",
    "shared-prompts/codex-qa-prompt.md",
    "fixtures/agent-semantic-completion-intents.json",
    "fixtures/agent-semantic-completion-benchmark.jsonl",
    "fixtures/benchmark-thresholds.json",
]

VALID_STATUSES = {
    "Unknown",
    "Completed",
    "Failed",
    "Blocked",
    "NeedsHumanInput",
    "InProgress",
    "Refused",
}


def fail(message: str) -> None:
    print(f"FAIL: {message}", file=sys.stderr)
    raise SystemExit(1)


def main() -> None:
    for rel in REQUIRED_FILES:
        if not (ROOT / rel).is_file():
            fail(f"Missing required file: {rel}")

    manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
    if manifest.get("targetSolution") != "CanDoItAll.AgentFramework.SemanticCompletion.slnx":
        fail("Unexpected target solution name")

    intents = json.loads((ROOT / "fixtures/agent-semantic-completion-intents.json").read_text(encoding="utf-8"))
    if not intents.get("intents"):
        fail("Intent fixture has no intents")

    statuses = {intent.get("status") for intent in intents["intents"]}
    unknown = statuses - VALID_STATUSES
    if unknown:
        fail(f"Intent fixture has unknown statuses: {sorted(unknown)}")

    benchmark_path = ROOT / "fixtures/agent-semantic-completion-benchmark.jsonl"
    rows = []
    with benchmark_path.open("r", encoding="utf-8") as handle:
        for line_number, line in enumerate(handle, start=1):
            line = line.strip()
            if not line:
                continue
            try:
                row = json.loads(line)
            except json.JSONDecodeError as exc:
                fail(f"Invalid JSONL at line {line_number}: {exc}")
            if row.get("expectedStatus") not in VALID_STATUSES:
                fail(f"Invalid expectedStatus at line {line_number}: {row.get('expectedStatus')}")
            if not row.get("caseId") or not row.get("text"):
                fail(f"Missing caseId/text at line {line_number}")
            rows.append(row)

    if len(rows) < 50:
        fail("Benchmark fixture should contain at least 50 cases")

    hard_negatives = [row for row in rows if row.get("isHardNegative")]
    if len(hard_negatives) < 10:
        fail("Benchmark fixture should contain at least 10 hard negatives")

    completed = [row for row in rows if row.get("expectedStatus") == "Completed"]
    if len(completed) < 10:
        fail("Benchmark fixture should contain at least 10 completed cases")

    thresholds = json.loads((ROOT / "fixtures/benchmark-thresholds.json").read_text(encoding="utf-8"))
    if thresholds.get("maximumHardNegativeFalseCompleted") != 0:
        fail("Hard-negative false-completed threshold must be zero")

    print("Bundle validation passed")
    print(f"Benchmark rows: {len(rows)}")
    print(f"Hard negatives: {len(hard_negatives)}")


if __name__ == "__main__":
    main()

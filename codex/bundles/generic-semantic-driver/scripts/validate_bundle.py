#!/usr/bin/env python3
from __future__ import annotations

import argparse
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

REQUIRED_FILES = [
    "README.md",
    "manifest.json",
    "inputs/00-original-request.md",
    "requirements/01-normalized-requirements.md",
    "analysis/01-current-state.md",
    "analysis/02-assumptions-and-risks.md",
    "architecture/01-target-solution.md",
    "architecture/02-target-file-layout.md",
    "plan/01-phase-plan.md",
    "traceability/01-requirement-map.md",
    "shared-prompts/codex-master-prompt.md",
    "shared-prompts/codex-qa-prompt.md",
    "reviews/00-bundle-self-review.md",
    "reviews/01-execution-report.md",
    "subbundles/01-generic-semantic-core/README.md",
    "subbundles/02-agent-completion-adapter-and-guards/README.md",
    "subbundles/03-tests-docs-and-readiness/README.md",
]

PLAN_REQUIRED_SECTIONS = [
    "## Subbundle Dependency Map",
    "## Critical Subbundles",
    "## Phase Gates",
]

RISK_REQUIRED_SECTIONS = [
    "## Critical Path Risks",
    "## Validation Risks",
    "## Reopen Triggers",
]

SUBBUNDLE_REQUIRED_SECTIONS = [
    "## Status",
    "## Objective",
    "## Covered Inputs",
    "## Prerequisites",
    "## Exact Source References",
    "## Dependency Impact",
    "## Validation Depth",
    "## Implementation Steps",
    "## Do Not Do",
    "## Acceptance Checklist",
    "## Proof Required",
    "## Browser Validation Logging",
    "## Progression Gate",
    "## Suggested Agent Prompt",
]

REPORT_REQUIRED_SECTIONS = [
    "## Status",
    "## Subbundle Gate Results",
    "## Browser Validation Analytics",
    "## Analytics Review",
    "## Raw Note Closure",
]


def fail(message: str) -> None:
    print(f"FAIL: {message}", file=sys.stderr)
    raise SystemExit(1)


def read(rel: str) -> str:
    path = ROOT / rel
    if not path.is_file():
        fail(f"Missing required file: {rel}")
    return path.read_text(encoding="utf-8")


def require_sections(rel: str, sections: list[str]) -> None:
    text = read(rel)
    for section in sections:
        if section not in text:
            fail(f"{rel} is missing section {section}")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--stage", choices=["prepared", "completed"], required=True)
    args = parser.parse_args()

    for rel in REQUIRED_FILES:
        read(rel)

    require_sections("plan/01-phase-plan.md", PLAN_REQUIRED_SECTIONS)
    require_sections("analysis/02-assumptions-and-risks.md", RISK_REQUIRED_SECTIONS)
    require_sections("reviews/01-execution-report.md", REPORT_REQUIRED_SECTIONS)

    for subbundle in [
        "subbundles/01-generic-semantic-core/README.md",
        "subbundles/02-agent-completion-adapter-and-guards/README.md",
        "subbundles/03-tests-docs-and-readiness/README.md",
    ]:
        require_sections(subbundle, SUBBUNDLE_REQUIRED_SECTIONS)
        text = read(subbundle)
        if "C:\\repositories\\" not in text:
            fail(f"{subbundle} must contain absolute source references")

    plan = read("plan/01-phase-plan.md")
    if "```mermaid" not in plan:
        fail("Phase plan must include a mermaid dependency map")

    report = read("reviews/01-execution-report.md")
    if args.stage == "completed" and "Pending" in report:
        fail("Completed stage cannot contain Pending entries in execution report")

    print(f"Bundle validation passed for stage {args.stage}")


if __name__ == "__main__":
    main()

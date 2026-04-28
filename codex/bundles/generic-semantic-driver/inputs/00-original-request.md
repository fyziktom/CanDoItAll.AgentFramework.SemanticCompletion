# Original Request

Date: 2026-04-28

User request:

> ok, lets think about it in more generic way.
> I expected to use it as fallback or double check of agents response, not as main source of truth. I expect agents that will usue gpt5.5 and similar strong models will not need that, but smaller local ollama hosted models could benefit from such a fallback.
> but we must tune it first. thats why we do it in separated repo to have kind of sandbox before we will decide to fully intgrate it.
> use [$candoitall-bundle-workflow](C:\Users\dell\.codex\skills\candoitall-bundle-workflow\SKILL.md) to implement your recommendations. make it more generic so we can use it more flexible than now.

Prior architecture review conclusions to preserve:

- Keep semantic status as fallback, double-check, or telemetry.
- Never override validated structured output contracts or finalizer results.
- Make the reusable part a generic semantic ranking/classification kernel.
- Keep agent completion as one domain adapter.
- Support future use in searchbars and catalog ranking through hybrid lexical plus semantic search.
- Tune hard negatives such as `Implementation is complete but tests are still failing`.

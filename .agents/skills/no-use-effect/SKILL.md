---
name: no-use-effect
description: ALWAYS ACTIVE for this repository. Enforce a strict no-direct-useEffect rule in React and React Native code. Use when writing, editing, reviewing, or refactoring component code, custom hooks, client data flows, lifecycle-style logic, side effects, state synchronization, subscriptions, or event-driven UI behavior. Components must never import or call useEffect directly; prefer derived state, event handlers, useMemo, useSyncExternalStore, key-based resets, data-fetching libraries, or useMountEffect for true mount-only external synchronization.
---

# No Direct useEffect

Never call `useEffect` directly inside a component in this repository.

Use `useMountEffect` only for true mount-only synchronization with an external system. Keep component logic in render, event handlers, derived values, or dedicated hooks.

## Workflow

1. Inspect whether the logic can be derived during render. If yes, compute it inline or with `useMemo`.
2. If a user action triggers the behavior, move the logic into the event handler.
3. If the code fetches remote data, use the project's fetching/query pattern instead of fetch-in-effect.
4. If the code subscribes to external state, prefer `useSyncExternalStore`.
5. If the code only needs mount-time setup and teardown with an external system, use `useMountEffect` from `@/hooks/use-mount-effect`.
6. If local state should restart when an identifier changes, reset with a `key` prop instead of effect choreography.

## Rules

- Never import `useEffect` from `react` in a component file.
- Never call `React.useEffect(...)` in a component file.
- Keep mirrored or synchronized state out of effects. Derive it from props or other state.
- Keep submit, click, toggle, and procedural user flows in handlers, not in effect-triggered flag chains.
- Prefer query/data libraries or framework primitives for fetching over manual effect fetching.
- Use `useMountEffect` only for true mount-time setup/cleanup with external systems.
- If none of the approved patterns fit, stop and read [references/patterns.md](references/patterns.md) before adding lifecycle code.

## Local Conventions

- The approved mount wrapper is [`web/src/hooks/use-mount-effect.ts`](/home/helion/Workspace/daeha/voc/web/src/hooks/use-mount-effect.ts).
- Lint failures for direct `useEffect` must point back to this skill and to [references/patterns.md](references/patterns.md).
- When changing frontend files, finish by running `cd web && tsgo -b` and `cd web && pnpm lint`.
- Add or update tests whenever you change the enforcement behavior.

## Reference

Load [references/patterns.md](references/patterns.md) when choosing a replacement for an existing effect or when a lint failure needs concrete migration examples.

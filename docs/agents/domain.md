# Domain Docs

How the engineering skills should consume this repo's domain documentation when exploring the codebase.

## Before exploring, read these

- **`GLOSSARY.md`** at the repo root.
- **`docs/decisions/`**: read the ADRs that touch the area you're about to work in.

If either doesn't exist, **proceed silently**. Don't flag its absence or suggest creating it upfront. The `/domain-modeling` skill creates these lazily when terms or decisions get resolved.

## File structure

This is a single-context repo:

```
/
├── GLOSSARY.md
├── docs/decisions/
│   └── 0001-adopt-agents-md.md
├── apps/
└── libs/
```

ADRs go in `docs/decisions/`, named `NNNN-title.md`. Where a skill says `docs/adr/`, use `docs/decisions/` instead. Don't create `docs/adr/`.

## Use the glossary's vocabulary

When your output names a domain concept (in an issue title, a refactor proposal, a hypothesis, a test name), use the term as defined in `GLOSSARY.md`. Don't drift to synonyms the glossary explicitly avoids.

If the concept you need isn't in the glossary yet, either you're inventing language the project doesn't use (reconsider) or there's a real gap (note it for `/domain-modeling`).

## Flag ADR conflicts

If your output contradicts an existing ADR, say so explicitly rather than silently overriding it:

> _Contradicts ADR-0001 (adopt AGENTS.md), but worth reopening because…_

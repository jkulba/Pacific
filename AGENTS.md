# AGENTS.md

This file guides AI coding agents (Claude Code, Codex, Copilot, Cursor, etc.) working in this repository. It is the single source of truth for agent instructions. Don't add a `CLAUDE.md` or other tool-specific instruction file that duplicates it. The root `CLAUDE.md` only imports this file, so don't add instructions to it.

## Overview

Pacific is a polyglot monorepo for apps and libraries. There's no root build system. Each project brings its own toolchain, and you build and test it from its own folder.

Current projects:

- `apps/service`: ASP.NET Core web API on .NET 10.
- `apps/web`: React sign-in app (Vite, TypeScript) that calls the service.

## Layout

- `apps/<name>/`: deployable things (services, CLIs, web/desktop apps).
- `libs/<name>/`: reusable code consumed by apps and other libs.
- `databases/`: shared database schemas, migrations, and seed data used by apps and libs.
- `tools/`: repo-level dev scripts (scaffolding, codegen, CI helpers), including `setup-repo.sh` for GitHub settings.
- `docs/`: cross-project docs.
  - `docs/architecture/`: architecture overviews and diagrams.
  - `docs/decisions/`: architecture decision records, named `NNNN-title.md`.
  - `docs/requirements/`: product and feature requirements.
  - `docs/runbooks/`: operational procedures.
  - `docs/agents/`: config read by agent skills (issue tracker, triage labels, domain docs).
- `context/specs/`: specs written for agents to implement against.
- `.claude/skills/<name>/SKILL.md`: repo skills (YAML frontmatter with `name` and `description`, then instructions).
- `.claude/agents/<name>.md`: repo subagents (YAML frontmatter with `name`, `description`, and optionally `tools` and `model`). Create the folder when you add the first one.
- `.claude/settings.json`, when present, is shared and committed. `.claude/settings.local.json` is personal and gitignored.
- `.github/workflows/`: CI and agent workflows.

## Conventions

- **Dependency direction:** apps can depend on libs, and libs can depend on other libs. Nothing may depend on `apps/`.
- **Project folder contract:** every `apps/*` and `libs/*` folder has a `README.md` with build, test, and run commands, its own manifest (`*.csproj`, `package.json`, `pyproject.toml`, `go.mod`, ...), and tests placed where that language normally puts them.
- **Commands:** look in the project's README or its own `AGENTS.md`. Run them from inside the project folder.
- **Language-specific root files** (e.g. `Directory.Build.props` and `.slnx` for .NET, `pnpm-workspace.yaml` for TS) live inside the project folder until a second project in that language exists, then move up to share.
- **Project-specific guidance** belongs in an `AGENTS.md` inside the project folder, not here. Keep this file a map of the repo.
- The root `.gitignore` started as the Visual Studio template. Extend it when you add a new language.
- **Commit and PR authorship:** commits list only human contributors. Don't add `Co-Authored-By` trailers or any other AI attribution to commit messages, and don't end PR descriptions with "Generated with Claude Code" or any similar footer.
- **Commit message headers:** use the Angular format `<type>(<scope>): <summary>`.
  - `type` is one of `build`, `ci`, `docs`, `feat`, `fix`, `perf`, `refactor`, `test`.
  - `scope` is optional: the project folder name (e.g. `feat(billing-api): ...`), or `repo` for root-level changes.
  - `summary` is imperative, present tense, lowercase first letter, no trailing period, and the whole header stays under 100 characters.

## Agent skills

### Issue tracker

Issues and specs live in GitHub Issues, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` at the root, with ADRs in `docs/decisions/`. See `docs/agents/domain.md`.

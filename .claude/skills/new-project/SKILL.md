---
name: new-project
description: Scaffold a new app or library in this monorepo following the project folder contract. Use when the user asks to create, add, or start a new app, service, CLI, or library.
---

# New project

Creates `apps/<name>/` or `libs/<name>/` that meets the repo's project folder contract.

## Steps

1. Work out from the request:
   - **Kind**: `app` (deployable: service, CLI, web/desktop app) or `lib` (reusable code). If it's unclear, ask.
   - **Name**: kebab-case, unique across `apps/` and `libs/`.
   - **Language/toolchain**: ask if it isn't stated. Don't guess.
2. Create the folder under `apps/` or `libs/`. Then delete that directory's `.gitkeep` if it's still there.
3. Initialize it with the language's own tooling (e.g. `dotnet new`, `npm init`/`pnpm init`, `uv init`, `go mod init`, `cargo init`) so the manifest is idiomatic.
4. Add tests where that language normally puts them, plus one passing placeholder test.
5. Add `README.md` with a one-line purpose, plus build, test, and run commands.
6. Add a project `AGENTS.md` only if its commands or conventions differ from what the README already says.
7. If this is the **second** project in the same language, propose the shared root files for that language (e.g. `Directory.Build.props` + `.slnx`, `pnpm-workspace.yaml`) before you add them.
8. Extend the root `.gitignore` for the language's build outputs if they aren't already covered.
9. Build the project and run its tests to confirm the scaffold works.

## Rules

- Libraries must never depend on anything in `apps/`.
- Don't add CI, Docker, or extra dependencies unless asked.

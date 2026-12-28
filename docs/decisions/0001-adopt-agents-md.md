# 0001. Adopt AGENTS.md as the single agent instruction file

- Status: accepted
- Date: 2026-10-09

## Context

Several AI coding agents (Claude Code, Codex, Copilot, Cursor) work in this repo. Each tool has historically read its own instruction file, such as `CLAUDE.md` or `.cursorrules`. Keeping several copies in sync is error prone. [`AGENTS.md`](https://agents.md) is a shared convention that several of these tools read.

## Decision

The root `AGENTS.md` is the only agent instruction file. Projects that need extra guidance add their own `AGENTS.md` in the project folder. We don't add `CLAUDE.md` or other tool-specific instruction files that duplicate it. The one exception is a thin file that only imports `AGENTS.md`, as described under Consequences.

Tool-specific features that have no shared format go in that tool's folder. For Claude Code, skills go in `.claude/skills/`, subagents go in `.claude/agents/`, and shared settings go in `.claude/settings.json`. Both Claude GitHub workflows, `claude.yml` and `claude-code-review.yml`, add a system prompt line telling Claude to follow `AGENTS.md`, in case the Claude Code version they run doesn't read it on its own.

## Consequences

- Instructions live in one place, so every agent sees the same conventions.
- Skills, subagents, and settings in `.claude/` only apply to Claude Code.
- Instructions that only apply to one tool can't live in `AGENTS.md`, so they go in that tool's skills or settings instead.
- If a tool doesn't read `AGENTS.md`, the fallback is a one-line tool-specific file that imports it, such as a `CLAUDE.md` containing `@AGENTS.md`.
- We use that fallback for Claude Code. Its `code-review` plugin only collects `CLAUDE.md` files, so the root `CLAUDE.md` imports `AGENTS.md`.

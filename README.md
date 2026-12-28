# Pacific

A polyglot monorepo for apps and libraries.

| Path | Contents |
| --- | --- |
| `apps/` | Deployable applications: services, CLIs, web/desktop apps |
| `libs/` | Shared libraries used by apps and other libs |
| `databases/` | Shared database schemas, migrations, and seed data used by apps and libs |
| `tools/` | Repo dev scripts |
| `docs/` | Cross-project docs: architecture, decisions, requirements, runbooks |
| `context/` | Specs for AI agents to implement against |
| `AGENTS.md` | Guidance for AI coding agents (the only agent instruction file; `CLAUDE.md` just imports it) |
| `.claude/` | Claude Code skills, subagents, and shared settings |
| `.github/` | CI and agent workflows |

Each project under `apps/` or `libs/` is self-contained, with its own README, build file, and tests. Apps can depend on libs, but libs never depend on apps.

## Matt Pocock skills

This repo is configured for [Matt Pocock's skills](https://github.com/mattpocock/skills), a set of agent skills for planning, test-driven development, debugging, code review and issue triage. The steps below are for Claude Code. For other agents, see the [upstream installation guide](https://github.com/mattpocock/skills#installation-30-second-setup).

### Install globally

```bash
claude plugin install mattpocock-skills@claude-plugins-official
```

This installs the plugin at user scope (the default), so it's available in every project on your machine.

### Enable

Installing the plugin normally enables it. To check its status, or to turn it back on if it's disabled:

```bash
claude plugin list
claude plugin enable mattpocock-skills@claude-plugins-official
```

Then start a new Claude Code session, or run `/reload-plugins` in an open one.

To turn it off, run `claude plugin disable mattpocock-skills@claude-plugins-official`.

### Repo setup

The per-repo files are already in place (`tools/setup-repo.sh` creates the labels): see [Agent skills in `AGENTS.md`](AGENTS.md#agent-skills) and the files in [`docs/agents/`](docs/agents/). In a different repo, run `/mattpocock-skills:setup-matt-pocock-skills` once before using the engineering skills.

### Common skills

Run `/mattpocock-skills:ask-matt` if you're not sure which one fits.

| Skill | Use it to |
| --- | --- |
| `grill-with-docs` | Stress-test a plan and record the terms and decisions |
| `to-spec` | Turn the conversation into a spec issue |
| `to-tickets` | Break a spec or plan into tickets |
| `implement` | Build from a spec or tickets |
| `tdd` | Work test-first |
| `diagnosing-bugs` | Track down a hard bug or performance regression |
| `code-review` | Review changes against repo standards and the spec |
| `triage` | Move issues through the triage labels |

Each is invoked as `/mattpocock-skills:<skill>`.

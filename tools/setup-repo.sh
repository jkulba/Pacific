#!/usr/bin/env bash
# Applies the GitHub settings that a template does not copy. Safe to re-run.
# Run it after the first push: the ruleset blocks direct pushes to main.
set -euo pipefail

usage() {
  echo "usage: tools/setup-repo.sh [owner/repo]" >&2
  exit 2
}

[[ $# -le 1 && "${1:-}" != -* ]] || usage
dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="${1:-$(gh repo view --json nameWithOwner --jq .nameWithOwner)}"
echo "Configuring $repo"

echo "- merge settings"
gh repo edit "$repo" --delete-branch-on-merge --enable-merge-commit=false \
  --enable-squash-merge --enable-rebase-merge \
  --enable-wiki=false --enable-projects=false

echo "- triage labels"
label() { gh label create "$1" --repo "$repo" --description "$2" --color "$3" --force; }
label needs-triage "Maintainer needs to evaluate this issue" d4c5f9
label needs-info "Waiting on reporter for more information" fbca04
label ready-for-agent "Fully specified, ready for an AFK agent" 0e8a16
label ready-for-human "Requires human implementation" 1d76db
label wontfix "This will not be worked on" ffffff

echo "- Claude secret"
if gh secret list --repo "$repo" --json name --jq '.[].name' | grep -qx CLAUDE_CODE_OAUTH_TOKEN; then
  echo "  already set"
elif [[ -t 0 ]]; then
  echo "  paste a token from 'claude setup-token'"
  gh secret set CLAUDE_CODE_OAUTH_TOKEN --repo "$repo"
else
  echo "  not set; run: gh secret set CLAUDE_CODE_OAUTH_TOKEN --repo $repo"
fi

echo "- main branch ruleset"
if gh api "repos/$repo/rulesets" --jq '.[].name' | grep -qx main; then
  echo "  already exists"
else
  gh api --method POST "repos/$repo/rulesets" --input "$dir/ruleset-main.json" --silent
fi

echo "Done. Give the Claude GitHub App access to $repo: https://github.com/apps/claude"

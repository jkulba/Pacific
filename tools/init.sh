#!/usr/bin/env bash
# Run once in a repo generated from this template: renames the placeholder
# project name, optionally removes the sample service, then deletes itself.
set -euo pipefail

usage() {
  echo "usage: tools/init.sh <Name> [--no-service]" >&2
  echo "  <Name> is a .NET namespace, such as Acme or Acme.Shop" >&2
  exit 2
}

name=""
service=true
for arg in "$@"; do
  case "$arg" in
    --no-service) service=false ;;
    -*) usage ;;
    *) [[ -z "$name" ]] || usage; name="$arg" ;;
  esac
done
[[ "$name" =~ ^[A-Z][A-Za-z0-9]*(\.[A-Z][A-Za-z0-9]*)*$ ]] || usage

cd "$(dirname "${BASH_SOURCE[0]}")/.."
if [[ -n "$(git status --porcelain)" ]]; then
  echo "error: commit or stash your changes first" >&2
  exit 1
fi

# Portable in-place edit (GNU and BSD sed disagree about -i).
edit() {
  local script="$1" file="$2" tmp
  tmp="$(mktemp)"
  sed -E "$script" "$file" > "$tmp"
  cat "$tmp" > "$file"
  rm -f "$tmp"
}

# Drop the template-only instructions.
edit '/<!-- template:start -->/,/<!-- template:end -->/d' README.md

if [[ "$service" == false ]]; then
  git rm -rq apps/service .github/workflows/service.yml global.json
  rm -rf apps/service
  edit 's/^- `apps\/service`:.*/- None yet./' AGENTS.md
fi

# Replace the whole word "Five" (case-sensitive) in file contents.
word='(^|[^A-Za-z0-9_])Five([^A-Za-z0-9_]|$)'
{ git grep -lwI Five -- README.md AGENTS.md .claude .github apps libs || true; } |
  while IFS= read -r file; do
    edit "s/$word/\1$name\2/g; s/$word/\1$name\2/g" "$file"
  done

# Rename files and folders, deepest first.
if [[ "$service" == true ]]; then
  find apps libs -depth -name 'Five.*' -not -path '*/bin/*' -not -path '*/obj/*' |
    while IFS= read -r path; do
      base="$(basename "$path")"
      mv "$path" "$(dirname "$path")/$name.${base#Five.}"
    done
  # Stale build output still refers to the old names.
  find apps libs -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
fi

rm tools/init.sh
git add -A

echo "Initialized as $name. Review with 'git diff --cached', then commit and push."

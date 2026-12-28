#!/usr/bin/env bash
# Starts, stops, builds, and cleans the Pacific API. See usage() for the targets.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

solution=Pacific.slnx
project=src/Pacific.Api
# The API executable's command line starts with its full path under bin/, which
# is how 'stop' finds it from any terminal.
api_pattern="^$PWD/$project/bin/.*/Pacific\.Api( |$)"

usage() {
  cat >&2 <<USAGE
usage: ./run.sh <start|stop|build|clean>
  start  stop, clean, build, then start the API in the background
  stop   stop a running API
  build  build the solution and run the tests
  clean  remove bin and obj from every src and tests project
USAGE
  exit 2
}

stop() {
  if ! pgrep -f "$api_pattern" >/dev/null; then
    echo "API is not running."
    return
  fi

  echo "Stopping API..."
  pkill -TERM -f "$api_pattern" || true
  for _ in {1..50}; do
    if ! pgrep -f "$api_pattern" >/dev/null; then
      echo "Stopped."
      return
    fi
    sleep 0.2
  done

  echo "API did not stop within 10s; killing it."
  pkill -KILL -f "$api_pattern" || true
}

clean() {
  echo "Removing bin and obj..."
  rm -rf src/*/bin src/*/obj tests/*/bin tests/*/obj
}

build() {
  dotnet build "$solution"
  dotnet test --solution "$solution" --no-build
  # dotnet test leaves this behind; rmdir only removes it if it is empty.
  rmdir TestResults 2>/dev/null || true
}

start() {
  stop
  clean
  dotnet build "$solution"

  # The API keeps writing to this terminal after the script returns.
  dotnet run --no-build --project "$project" </dev/null &
  local job=$!
  # Return only once 'stop' is able to find the API.
  until pgrep -f "$api_pattern" >/dev/null; do
    if ! kill -0 "$job" 2>/dev/null; then
      echo "API failed to start." >&2
      exit 1
    fi
    sleep 0.2
  done
}

[[ $# -eq 1 ]] || usage
case $1 in
  start | stop | build | clean) "$1" ;;
  *) usage ;;
esac

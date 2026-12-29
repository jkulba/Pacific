#!/usr/bin/env bash
# Starts, stops, builds, and cleans the Pacific API. See usage() for the targets.
set -euo pipefail

# -P resolves symlinks, because the running API reports its real path.
cd -P "$(dirname "${BASH_SOURCE[0]}")"

solution=Pacific.slnx
project=src/Pacific.Api
# The port of the launch profile that 'start' uses, in Properties/launchSettings.json.
port=5186
# The API executable's command line starts with its full path under bin/, which
# is how 'stop' finds it from any terminal.
# pgrep reads a regex, so escape any special characters in the folder names.
root=$(printf '%s' "$PWD" | sed 's/[][\.^$*+?(){}|]/\\&/g')
api_pattern="^$root/$project/bin/.*/Pacific\.Api( |$)"

usage() {
  cat >&2 <<USAGE
usage: ./run.sh <start|stop|build|test|clean>
  start  stop, clean, build, then start the API in the background; fails unless it comes up
  stop   stop a running API
  build  build the solution and run the tests
  test   run the tests with code coverage, and report it in TestResults/coverage;
         further arguments go to dotnet test
  clean  remove bin, obj and test results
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
  echo "Removing bin, obj and test results..."
  rm -rf src/*/bin src/*/obj tests/*/bin tests/*/obj TestResults
}

build() {
  dotnet build "$solution"
  dotnet test --solution "$solution" --no-build
  # dotnet test leaves this behind; rmdir only removes it if it is empty.
  rmdir TestResults 2>/dev/null || true
}

# Sockets listening on the API's port, with the pid of each one that is ours to see.
# Named run_tests because test is a shell builtin.
run_tests() {
  local status=0
  # Results of an earlier run would be merged into this one.
  rm -rf TestResults
  dotnet tool restore
  dotnet test --solution "$solution" --results-directory TestResults \
    --coverage --coverage-output-format cobertura "$@" || status=$?

  # Report what was covered even if a test failed, then fail.
  if compgen -G 'TestResults/*.cobertura.xml' >/dev/null; then
    dotnet reportgenerator '-reports:TestResults/*.cobertura.xml' -targetdir:TestResults/coverage \
      '-reporttypes:Html;TextSummary;MarkdownSummaryGithub' \
      '-assemblyfilters:+Pacific.*;-*.Tests' '-filefilters:-*/obj/*' -verbosity:Warning
    cat TestResults/coverage/Summary.txt
    echo "HTML report: $PWD/TestResults/coverage/index.html"
  fi
  return "$status"
}

listeners() {
  ss -H -ltnp "sport = :$port"
}

# Whether the API process itself is listening, rather than something else on the port.
is_up() {
  local pid
  for pid in $(pgrep -f "$api_pattern"); do
    if [[ $(listeners) == *"pid=$pid,"* ]]; then
      return 0
    fi
  done
  return 1
}

start() {
  if ! command -v ss >/dev/null; then
    echo "'start' needs ss (from iproute2)." >&2
    exit 1
  fi

  stop
  clean
  dotnet build "$solution"

  # Kestrel carries on if only one of the loopback addresses is taken, so check first.
  if [[ -n $(listeners) ]]; then
    echo "Port $port is already in use; not starting the API." >&2
    exit 1
  fi

  # The API keeps writing to this terminal after the script returns.
  dotnet run --no-build --project "$project" </dev/null &
  local job=$!
  local deadline=$((SECONDS + 60))
  until is_up; do
    if ! kill -0 "$job" 2>/dev/null; then
      echo "API failed to start." >&2
      exit 1
    fi
    if ((SECONDS >= deadline)); then
      echo "API did not start within 60s; stopping it." >&2
      stop
      exit 1
    fi
    sleep 0.2
  done
  echo "API is up on port $port."
}

[[ $# -ge 1 ]] || usage
target=$1
shift
# Only test takes further arguments.
[[ $target == test || $# -eq 0 ]] || usage
case $target in
  start | stop | build | clean) "$target" ;;
  test) run_tests "$@" ;;
  *) usage ;;
esac

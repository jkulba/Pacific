#!/usr/bin/env bash
# Creates the Pacific database and its tables. Safe to run again. See README.md.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

if [[ -z ${SQLCMDPASSWORD:-} ]]; then
  echo "SQLCMDPASSWORD is not set. Set it to the SQL Server password, then run this again." >&2
  exit 1
fi
export SQLCMDPASSWORD
export SQLCMDUSER=${SQLCMDUSER:-sa}

# Use the local sqlcmd if there is one, otherwise the one in the SQL Server
# container. Setting SQL_CONTAINER picks the container either way.
if [[ -z ${SQL_CONTAINER:-} ]] && command -v sqlcmd >/dev/null; then
  export SQLCMDSERVER=${SQLCMDSERVER:-localhost,1433}
  sqlcmd=(sqlcmd)
else
  sqlcmd=(docker exec -i -e SQLCMDPASSWORD -e SQLCMDUSER
    "${SQL_CONTAINER:-mssql-server}" /opt/mssql-tools18/bin/sqlcmd)
fi

for script in [0-9]*.sql; do
  database=Pacific
  [[ $script == 000-* ]] && database=master
  echo "Running $script against $database..."
  # -b fails on the first SQL error; -C accepts the server's self-signed certificate.
  "${sqlcmd[@]}" -b -C -I -d "$database" -i /dev/stdin <"$script"
done
echo "Done."

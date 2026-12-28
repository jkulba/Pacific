# identity database

SQL scripts for the `Pacific` database, which holds customers and users. The scripts own the schema, and EF Core only maps to it (see [ADR-0002](../../docs/decisions/0002-sql-scripts-own-the-schema.md)).

| Script | Run against | Creates |
|---|---|---|
| `000-create-database.sql` | `master` | the `Pacific` database |
| `001-create-customers.sql` | `Pacific` | `Customers` |
| `002-create-users.sql` | `Pacific` | `Users` |

## Run the scripts

You need a running SQL Server. By default `apply.sh` connects to `localhost,1433` as `sa`. It reads the password from `SQLCMDPASSWORD`, so it isn't stored in the repo or your shell history:

```sh
read -rsp 'SQL Server password: ' SQLCMDPASSWORD && export SQLCMDPASSWORD
./databases/identity/apply.sh
```

It's safe to run again: each script only creates what's missing. The table scripts refuse to run in any database other than `Pacific` and the `Pacific_test_<id>` databases that the tests create.

| Variable | Default | Purpose |
|---|---|---|
| `SQLCMDPASSWORD` | required | password |
| `SQLCMDUSER` | `sa` | login |
| `SQLCMDSERVER` | `localhost,1433` | server, when using a local `sqlcmd` |
| `SQL_CONTAINER` | `mssql-server` | Docker container to run `sqlcmd` in. Used when set, or when there is no local `sqlcmd` |

## Change the schema

Add the next numbered script, and make it safe to run again, because every script runs every time. Don't edit a script that has already run somewhere: the existence checks would skip the change. Then update the mapping in `Pacific.Infrastructure`.

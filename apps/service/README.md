# service

ASP.NET Core web API for Pacific, on .NET 10.

## Layout

- `src/Pacific.Api`: the web API host. Depends on Core and Infrastructure.
- `src/Pacific.Core`: domain logic. No project dependencies. Organized by topic, with a namespace for each folder; `tests/Pacific.Core.Tests` mirrors it:
  - `Accounts`: customers, users, their repository interface and provisioning.
  - `Authentication`: sign-in and lockout.
  - `Passwords`: password rules, hashing and pepper keys.
- `src/Pacific.Infrastructure`: data access and external integrations. Depends on Core.
- `tests/Pacific.*.Tests`: xUnit v3 tests, one project per `src` project.

Shared build settings live in `Directory.Build.props`. Package versions are managed centrally in `Directory.Packages.props`, so `PackageReference` items in `.csproj` files don't carry a `Version`.

## Prerequisites

- .NET 10 SDK
- SQL Server

## Pepper key

Stored password hashes are encrypted with a pepper key, which only the API has. The API doesn't start unless the current key is configured. Never commit a key.

| Setting | Value |
|---|---|
| `Auth__Pepper__CurrentKeyId` | the id of the key that new hashes use, 64 characters at most |
| `Auth__Pepper__Keys__<id>` | that key: 32 random bytes, base64 encoded |

To create a local key, run one of these from `apps/service`.

Store it in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which are kept in your home directory and read only in the Development environment (which `dotnet run` and `./run.sh start` use):

```sh
dotnet user-secrets --project src/Pacific.Api set Auth:Pepper:CurrentKeyId local
dotnet user-secrets --project src/Pacific.Api set Auth:Pepper:Keys:local "$(openssl rand -base64 32)"
```

Or set environment variables, which override user secrets:

```sh
export Auth__Pepper__CurrentKeyId=local
export Auth__Pepper__Keys__local="$(openssl rand -base64 32)"
```

That makes a new key in each shell. Once you have stored passwords, keep the key: they can't be verified without it. User secrets keep it for you.

The tests make up their own key, so they don't need one.

## Database

The `Pacific` database is created by the scripts in [`databases/identity/`](../../databases/identity/README.md).

The repository and API tests need a real SQL Server. Locally they read the connection string from the API's [user secrets](#create-a-user), so if you have set it there for `create-user`, there is nothing more to do. The `ConnectionStrings__Pacific` environment variable overrides it, and is how CI provides it. Never commit a connection string.

The tests ignore any database named in the connection string. They create their own `Pacific_test_<id>` database from the scripts and drop it afterwards, so the login needs permission to create databases. A test run that is killed can leave its database behind.

## Create a user

`create-user` adds a user, and its customer if there is none of that name. It doesn't start the API.

It needs the [pepper key](#pepper-key), the same one the API uses, and a connection string for the database. The database is `Pacific` unless the connection string names another, and must already [have its tables](../../databases/identity/README.md). Keep the connection string in user secrets or the `ConnectionStrings__Pacific` environment variable:

```sh
read -rsp 'SQL Server password: ' password
dotnet user-secrets --project src/Pacific.Api set ConnectionStrings:Pacific "Server=localhost,1433;User Id=sa;Password=$password;TrustServerCertificate=True"
```

Then run, from `apps/service`:

```sh
dotnet run --project src/Pacific.Api -- create-user --customer Acme --user ada
```

It asks for the password twice, without showing it. It can also read it from standard input, as one line, but it never takes it as an argument, and there is no default.

- A password is 15 to 128 characters. Spaces and Unicode are fine, and there are no composition rules. Common passwords, and passwords that contain the user name, are refused.
- A user name is unique across all customers, ignoring case.
- Customer names are matched ignoring case.

## Sign-in API

The API needs the [pepper key](#pepper-key) and the same [connection string](#create-a-user) as `create-user`, and doesn't start without them.

| Request | Answer |
|---|---|
| `POST /api/auth/login` `{ "userName", "password" }` | 200 with the current user, and the session cookie. 401 if the user may not sign in, without saying why. 429 over the [rate limit](#lockout-and-rate-limit) |
| `POST /api/auth/logout` | 204, and the cookie is cleared |
| `GET /api/auth/me` | 200 `{ userId, userName, customerId, customerName }`, or 401 |

Every request other than `GET`, `HEAD` and `OPTIONS` needs the header `X-CSRF: 1`, or it gets 403. No origin is allowed to call across sites.

The session is in a `__Host-Pacific` cookie, which is `Secure`, so clients only send it over HTTPS (browsers also allow `http://localhost`). It ends 8 hours after sign-in, and sooner if the user is disabled or their security stamp changes. Signing out clears the cookie in that client only, so a copy of it stays valid until the session ends.

## Lockout and rate limit

After 5 failed sign-ins in a row, an account is locked for 1 minute. Each failure after that doubles the lock, to at most 15 minutes. At 100 the account is disabled, which also ends its sessions. Signing in resets the count. Attempts made while an account is locked aren't counted, and get the same 401 as a wrong password.

There is no command to re-enable an account yet. Do it in SQL:

```sql
UPDATE Users SET IsDisabled = 0, AccessFailedCount = 0, LockoutEndUtc = NULL WHERE UserName = N'ada';
```

`POST /api/auth/login` also takes at most 100 requests a minute, counted across all clients, and answers 429 beyond that. So one client can use up the limit for everyone. Limits per client wait for the hosting spike (#11). The count is kept in memory, by each instance of the API.

## Rotate the pepper key

Nobody has to reset a password. A user still on an older key is moved to the current one the next time they sign in, which needs the older key to still be configured.

1. Make a new key: `openssl rand -base64 32`.
2. Add it as `Auth__Pepper__Keys__<new id>`, keeping the old key and `Auth__Pepper__CurrentKeyId` as they are, and restart. With more than one instance of the API, do this on all of them before the next step, so that every instance can read what any other writes.
3. Set `Auth__Pepper__CurrentKeyId` to the new id and restart.

An old key can be removed once no user is on it:

```sql
SELECT PepperKeyId, COUNT(*) AS Users FROM dbo.Users GROUP BY PepperKeyId;
```

Users who never sign in, and disabled users, stay on the old key. **If you remove a key that rows still use, those users can't sign in.** It looks to them like a wrong password and counts towards [lockout](#lockout-and-rate-limit). There is no password reset yet, so put the key back.

A hash made with a lower iteration count than the current one is redone at sign-in in the same way.

## Commands

Run these from `apps/service`.

`run.sh` wraps the common tasks:

```sh
./run.sh start  # stop, clean, build, then start the API in the background
./run.sh stop   # stop a running API
./run.sh build  # build the solution and run the tests
./run.sh test   # run the tests with code coverage
./run.sh clean  # remove bin, obj and test results
```

`start` returns once the API is listening, and fails if it stops first or port 5186 is already in use. It needs `ss`, so it runs on Linux.

`test` prints a coverage summary and writes an HTML report to `TestResults/coverage/index.html`. Arguments after `test` go to `dotnet test`. Coverage is collected by [Microsoft.Testing.Extensions.CodeCoverage](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-code-coverage) and reported by ReportGenerator, a local tool pinned in `dotnet-tools.json`. CI runs the same target and shows the summary on the workflow run's page. No minimum coverage is enforced.

The individual `dotnet` commands are below.

Build:

```sh
dotnet build Pacific.slnx
```

Test (Microsoft.Testing.Platform, set in the repo's `global.json`). A [connection string](#database) is needed, here and for `./run.sh build` and `./run.sh test`:

```sh
dotnet test --solution Pacific.slnx
```

Run the API:

```sh
dotnet run --project src/Pacific.Api
```

It listens on `http://localhost:5186`, with a health check at `/health`. Use `--launch-profile https` to also listen on `https://localhost:7032`. In Development, the OpenAPI document is served at `/openapi/v1.json`.

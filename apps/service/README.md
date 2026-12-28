# service

ASP.NET Core web API for Pacific, on .NET 10.

## Layout

- `src/Pacific.Api`: the web API host. Depends on Core and Infrastructure.
- `src/Pacific.Core`: domain logic. No project dependencies.
- `src/Pacific.Infrastructure`: data access and external integrations. Depends on Core.
- `tests/Pacific.*.Tests`: xUnit v3 tests, one project per `src` project.

Shared build settings live in `Directory.Build.props`. Package versions are managed centrally in `Directory.Packages.props`, so `PackageReference` items in `.csproj` files don't carry a `Version`.

## Prerequisites

- .NET 10 SDK
- SQL Server, for the tests. The API doesn't connect to it yet.

## Database

The `Pacific` database is created by the scripts in [`databases/identity/`](../../databases/identity/README.md).

The repository tests need a real SQL Server, and read its connection string from `ConnectionStrings__Pacific`. Set it in your shell; never commit it:

```sh
read -rsp 'SQL Server password: ' password
export ConnectionStrings__Pacific="Server=localhost,1433;User Id=sa;Password=$password;TrustServerCertificate=True"
```

The tests ignore any database named in the connection string. They create their own `Pacific_test_<id>` database from the scripts and drop it afterwards, so the login needs permission to create databases. A test run that is killed can leave its database behind.

## Commands

Run these from `apps/service`.

`run.sh` wraps the common tasks:

```sh
./run.sh start  # stop, clean, build, then start the API in the background
./run.sh stop   # stop a running API
./run.sh build  # build the solution and run the tests
./run.sh clean  # remove bin and obj from every src and tests project
```

The individual `dotnet` commands are below.

Build:

```sh
dotnet build Pacific.slnx
```

Test (Microsoft.Testing.Platform, set in the repo's `global.json`). `ConnectionStrings__Pacific` must be set, here and for `./run.sh build`:

```sh
dotnet test --solution Pacific.slnx
```

Run the API:

```sh
dotnet run --project src/Pacific.Api
```

It listens on `http://localhost:5186`, with a health check at `/health`. Use `--launch-profile https` to also listen on `https://localhost:7032`. In Development, the OpenAPI document is served at `/openapi/v1.json`.

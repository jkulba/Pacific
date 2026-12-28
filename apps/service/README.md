# service

ASP.NET Core web API for Five, on .NET 10.

## Layout

- `src/Five.Api`: the web API host. Depends on Core and Infrastructure.
- `src/Five.Core`: domain logic. No project dependencies.
- `src/Five.Infrastructure`: data access and external integrations. Depends on Core.
- `tests/Five.*.Tests`: xUnit v3 tests, one project per `src` project.

Shared build settings live in `Directory.Build.props`. Package versions are managed centrally in `Directory.Packages.props`, so `PackageReference` items in `.csproj` files don't carry a `Version`.

## Prerequisites

- .NET 10 SDK

## Commands

Run these from `apps/service`.

Build:

```sh
dotnet build Five.slnx
```

Test (Microsoft.Testing.Platform, set in the repo's `global.json`):

```sh
dotnet test --solution Five.slnx
```

Run the API:

```sh
dotnet run --project src/Five.Api
```

It listens on `http://localhost:5186`, with a health check at `/health`. Use `--launch-profile https` to also listen on `https://localhost:7032`. In Development, the OpenAPI document is served at `/openapi/v1.json`.

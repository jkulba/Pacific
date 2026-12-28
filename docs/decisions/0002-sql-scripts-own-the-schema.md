# 0002. SQL scripts own the database schema

- Status: accepted
- Date: 2026-12-28

## Context

The service stores customers and users in SQL Server and reads them with EF Core. The schema can be owned by EF Core, which generates migrations from the model, or by hand-written SQL. `databases/` holds schemas that apps and libs can share, so a schema shouldn't depend on one app's object model.

## Decision

Numbered SQL scripts in `databases/<name>/` own the schema. EF Core only maps to the tables they create. We don't use EF Core migrations, `EnsureCreated` or database scaffolding.

The scripts run in order, every time, so each one must be safe to run again.

## Consequences

- The schema is plain SQL: reviewable, and usable without .NET.
- The mapping can drift from the scripts. Repository tests build their database from the scripts and run against a real SQL Server to catch that.
- Schema changes are written by hand as new scripts. Nothing records which scripts have run, so a change that can't be made safe to repeat would need a migration tool, and a new decision.

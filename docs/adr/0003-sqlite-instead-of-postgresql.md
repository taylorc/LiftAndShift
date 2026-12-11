# SQLite instead of PostgreSQL

> **Superseded — the app is back on PostgreSQL.** The EF Core provider is now `Npgsql.EntityFrameworkCore.PostgreSQL`; Aspire provisions a persistent Postgres container (`AddPostgres("postgres").AddDatabase("liftandshift")`) and injects it as `ConnectionStrings:liftandshift`. The SQLite-era migrations were discarded and replaced by a single fresh `InitialCreate` generated for Postgres, so existing `database.sqlite` data is not carried over.

The old app ran on PostgreSQL. For a single-household, internally-hosted app, that's more operational weight than the workload needs, so we're switching to SQLite — also `Ardalis.CleanArchitecture.Template`'s own default provider. .NET Aspire orchestration is retained regardless, since it's an independent toggle on the template and still useful for composing the API and frontend together.

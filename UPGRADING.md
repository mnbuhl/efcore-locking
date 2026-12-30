# Upgrade from 1.x to 2.0

Version 2.0 ships PostgreSQL, MySQL and SQL Server locking in `EntityFrameworkCore.Locking`.

## Replace the locking package

Replace `EntityFrameworkCore.Locking.PostgreSQL`, `EntityFrameworkCore.Locking.MySql` or `EntityFrameworkCore.Locking.SqlServer` with `EntityFrameworkCore.Locking`. For example, in a PostgreSQL project:

```bash
dotnet remove package EntityFrameworkCore.Locking.PostgreSQL
dotnet add package EntityFrameworkCore.Locking --version 2.0.0
```

Check your solution with `dotnet package list --include-transitive`. Remove or upgrade every 1.x locking adapter, including adapters brought in by other projects or packages. If a dependency still uses a 1.x adapter, upgrade that dependency first. NuGet can restore a 1.x adapter alongside the 2.0 core, but the adapter fails at runtime.

Keep a direct reference to the EF Core provider used by the app. Add it explicitly if it previously came from the locking package.

| Database | EF Core provider package |
| --- | --- |
| PostgreSQL | `Npgsql.EntityFrameworkCore.PostgreSQL` |
| MySQL or MariaDB | `Microting.EntityFrameworkCore.MySql` |
| SQL Server | `Microsoft.EntityFrameworkCore.SqlServer` |

## Update imports

Use `using EntityFrameworkCore.Locking;` for `UseLocking()`, query extensions, `IDistributedLockHandle`, and locking exceptions. Remove the old locking provider imports, along with imports of `EntityFrameworkCore.Locking.Exceptions` and `EntityFrameworkCore.Locking.Abstractions`. Update any fully qualified references to use the root namespace.

Keep calling `UseLocking()` after the EF Core provider setup:

```csharp
using EntityFrameworkCore.Locking;
using Microsoft.EntityFrameworkCore;

services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString).UseLocking());
```

PostgreSQL's `ForNoKeyUpdate()` and `ForKeyShare()` also use the root namespace. Database-specific locking code lives inside the `EntityFrameworkCore.Locking` assembly.

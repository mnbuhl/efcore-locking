# Upgrade from 1.x to 2.0

Version 2.0 ships PostgreSQL, MySQL and SQL Server locking in `EntityFrameworkCore.Locking`.

## Replace the locking package

Replace `EntityFrameworkCore.Locking.PostgreSQL`, `EntityFrameworkCore.Locking.MySql` or `EntityFrameworkCore.Locking.SqlServer` with `EntityFrameworkCore.Locking`. For example, in a PostgreSQL project:

```bash
dotnet remove package EntityFrameworkCore.Locking.PostgreSQL
dotnet add package EntityFrameworkCore.Locking --version 2.0.0
```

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

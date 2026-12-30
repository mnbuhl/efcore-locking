# Samples

Both samples target **.NET 10**, reference the library source, and run against PostgreSQL, MySQL 8, or SQL Server.

## Quick start

```bash
# Start the default provider
docker compose -f samples/docker-compose.yml up -d postgres

# Run a sample after the database is ready
dotnet run --project samples/QueueProcessor
dotnet run --project samples/InventoryApi -- --urls http://localhost:5000
```

To switch providers, start the corresponding Compose service and set `DATABASE_PROVIDER` for each app:

| Compose service | `DATABASE_PROVIDER` |
|---|---|
| `postgres` | `PostgreSQL` (default) |
| `mysql` | `MySql` |
| `sqlserver` | `SqlServer` |

```bash
DATABASE_PROVIDER=MySql dotnet run --project samples/QueueProcessor
DATABASE_PROVIDER=SqlServer dotnet run --project samples/InventoryApi -- --urls http://localhost:5000
```

The SQL Server service accepts an `SQLSERVER_IMAGE` override if your Docker host needs a different image.

---

## QueueProcessor

**Use case:** Distributed worker queue — multiple concurrent consumers race to claim jobs without stepping on each other. A post-run maintenance sweep uses an advisory lock to ensure only one process requeues stale jobs.

**Key APIs:** `ForUpdate(LockBehavior.SkipLocked)`, `TryAcquireDistributedLockAsync`

```
samples/QueueProcessor/
├── Program.cs          # Seeds 20 jobs, runs 4 concurrent workers
├── JobDbContext.cs
├── Models.cs
└── QueueProcessor.csproj
```

**How it works:**

Each run adds a batch of 20 jobs to the demo database. Each worker opens a transaction and issues:

```csharp
var job = await db.Jobs
    .Where(j => j.Status == JobStatus.Pending)
    .OrderBy(j => j.CreatedAt)
    .ForUpdate(LockBehavior.SkipLocked)
    .FirstOrDefaultAsync();
```

`SkipLocked` lets a worker skip rows another worker has locked. When no unlocked pending rows remain, the worker exits. SQL Server can still wait on page-level or table-level locks.

After all workers finish, a maintenance sweep requeues any jobs stuck in `Processing` for more than 5 minutes:

```csharp
await using var sweepHandle = await db.Database.TryAcquireDistributedLockAsync("jobs:maintenance-sweep");
if (sweepHandle is null)
{
    Console.WriteLine("Another process is already running the sweep — skipping.");
}
else
{
    // requeue stale jobs ...
}
```

`TryAcquireDistributedLockAsync` returns `null` immediately if another process holds the lock, so the sweep never runs twice in parallel.

**Override connection string:**

```bash
dotnet run --project samples/QueueProcessor "Host=myhost;Database=queue;Username=...;Password=..."
# or
CONNECTION_STRING="..." dotnet run --project samples/QueueProcessor
```

---

## InventoryApi

**Use case:** HTTP API for inventory management — demonstrates row-level locking and advisory lock patterns on a single `Products` table.

**Key APIs:** `ForUpdate(NoWait)`, `ForShare()`, `ForNoKeyUpdate()`, `ForUpdate(Wait, timeout)`, `TryAcquireDistributedLockAsync`, `AcquireDistributedLockAsync`

```
samples/InventoryApi/
├── Program.cs          # All endpoints in one file (minimal API)
├── InventoryDbContext.cs
├── Models.cs
└── InventoryApi.csproj
```

**Endpoints:**

| Method | Path | Lock | Pattern |
|--------|------|------|---------|
| `GET` | `/products` | none | Plain read |
| `GET` | `/products/{id}/price` | `ForShare` | Consistent read, allows concurrent readers |
| `POST` | `/products/{id}/reserve?qty=N` | `ForUpdate(NoWait)` | Exclusive, fail-fast → 409 on contention |
| `PUT` | `/products/{id}/price` | PostgreSQL `ForNoKeyUpdate`, otherwise `ForUpdate` | Update the price under a row lock |
| `POST` | `/products/{id}/reserve-with-timeout?qty=N` | `ForUpdate(Wait, 500ms)` | Exclusive, wait up to 500 ms (1 second on MySQL) → 503 on timeout |
| `POST` | `/products/{id}/hold-lock` | `ForUpdate` | Hold the row lock for three seconds so another request can exercise contention |
| `POST` | `/inventory/snapshot` | `TryAcquireDistributedLock` | Advisory lock, non-blocking → 409 if already running |
| `GET` | `/products/price-sync-preview` | Shared advisory lock, exclusive on MySQL | Preview a price sync using the same key as the writer |
| `POST` | `/products/price-sync` | `AcquireDistributedLock(3s)` | Advisory lock, wait up to 3 s → 409 on timeout |
| `POST` | `/products/price-sync-transaction` | `AcquireDistributedLock(3s, scope: Transaction)` | PostgreSQL and SQL Server hold the lock until commit or rollback. MySQL returns 501. |

**Example calls:**

```bash
# Check price (shared lock)
curl http://localhost:5000/products/1/price

# Reserve 5 units (exclusive, fail-fast)
curl -X POST "http://localhost:5000/products/1/reserve?qty=5"

# Reserve with timeout
curl -X POST "http://localhost:5000/products/1/reserve-with-timeout?qty=5"

# Update price under a row lock
curl -X PUT "http://localhost:5000/products/1/price?newPrice=14.99"

# Take inventory snapshot (advisory lock, non-blocking — 409 if already running)
curl -X POST http://localhost:5000/inventory/snapshot

# Sync prices (advisory lock, waits up to 3 s — 409 on timeout)
curl -X POST http://localhost:5000/products/price-sync

# Sync prices with a transaction-owned advisory lock
curl -X POST http://localhost:5000/products/price-sync-transaction
```

To reproduce contention, hold product 1 and send both reservation requests while the lock is held:

```bash
curl -s -X POST http://localhost:5000/products/1/hold-lock &
sleep 0.5
curl -i -X POST "http://localhost:5000/products/1/reserve?qty=5"               # 409
curl -i -X POST "http://localhost:5000/products/1/reserve-with-timeout?qty=5"  # 503
wait
```

The transaction-scoped price sync starts a transaction before acquiring the lock and disposes the handle before committing. The lock remains held until commit or rollback. It shares `products:price-sync` with the session-scoped sync and preview, so those operations coordinate on the same key.

**API explorer:** Once running, open `http://localhost:5000/scalar` for the interactive Scalar UI (built on the .NET 10 OpenAPI endpoint at `/openapi/v1.json`).

**Override connection string:**

```bash
dotnet run --project samples/InventoryApi -- \
  --ConnectionStrings:Inventory "Host=myhost;Database=inventory;Username=...;Password=..."
```

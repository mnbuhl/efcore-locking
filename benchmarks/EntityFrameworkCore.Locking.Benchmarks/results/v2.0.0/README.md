# v2.0.0 benchmark results

Measured on 30 December 2026 from PR #27 at commit `a1c1e4b38b781fb3ba2a27e98c5461178e765bf2`, using the benchmark project's reference to the library source.

## Reproduce

```bash
git checkout a1c1e4b38b781fb3ba2a27e98c5461178e765bf2
dotnet run -c Release --project benchmarks/EntityFrameworkCore.Locking.Benchmarks -- --version=2.0.0 --filter '*'
```

The checkout selects the code under measurement. The version argument labels the output directory. All 38 cases use BenchmarkDotNet's default job and memory diagnoser.

## Environment

- Apple M3 Pro with 12 cores, macOS 27.3.1 (26C91), Darwin 27.3.0.
- BenchmarkDotNet 0.15.8, .NET SDK 11.0.100, and .NET 10.0.11 Arm64 RyuJIT with concurrent server GC.
- EF Core Relational 10.0.6, Npgsql and Microsoft SQL Server EF providers 10.0.0, and Microting MySQL 10.0.6.

## SQL generation

| Provider | No lock | ForUpdate | Added time | Allocated per operation (no lock → ForUpdate) |
| --- | ---: | ---: | ---: | ---: |
| PostgreSQL | 3.011 μs | 5.249 μs | 2.238 μs | 4.19 KB → 6.02 KB |
| MySQL | 3.076 μs | 5.215 μs | 2.139 μs | 4.49 KB → 6.33 KB |
| SQL Server | 2.971 μs | 5.195 μs | 2.224 μs | 4.49 KB → 6.33 KB |

Added time is the difference between the two means for each provider. BenchmarkDotNet uses `Postgres_NoLock` as the ratio baseline for this report, so the table above pairs each provider's own results.

These cases measure query construction and `ToQueryString()` with the EF compiled-query cache warmed. They stop before database execution. The tag scan cases measure in-memory string and collection lookups.

## Lock-tag scanning

| Untagged SELECT | Full-text scan | Leading-comment scan |
| --- | ---: | ---: |
| 64 characters | 5.789 ns | 1.669 ns |
| 1,024 characters | 77.192 ns | 1.649 ns |
| 65,536 characters | 4,686.966 ns | 9.953 ns |

Both scans in this table run on identical inputs, with setup checking that they agree. Both reported zero managed allocations. When the lock tag followed two custom comments, the leading-comment scan took 11.235 ns versus 6.213 ns for the full-text scan.

The run took 16 minutes and 28 seconds at normal process priority. BenchmarkDotNet flagged a potentially multimodal distribution for `TagScanMicroBenchmarks.New_Contains_Single` (mValue 2.93).

## Reports

| Benchmark | Markdown | CSV | HTML |
| --- | --- | --- | --- |
| SQL generation | [Markdown](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.SqlGenerationBenchmarks-report-github.md) | [CSV](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.SqlGenerationBenchmarks-report.csv) | [HTML](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.SqlGenerationBenchmarks-report.html) |
| SQL string lookup | [Markdown](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.InterceptorBenchmarks-report-github.md) | [CSV](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.InterceptorBenchmarks-report.csv) | [HTML](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.InterceptorBenchmarks-report.html) |
| Lock-tag scan comparison | [Markdown](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.LockTagScanBenchmarks-report-github.md) | [CSV](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.LockTagScanBenchmarks-report.csv) | [HTML](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.LockTagScanBenchmarks-report.html) |
| Tag collection lookup | [Markdown](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.TagScanMicroBenchmarks-report-github.md) | [CSV](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.TagScanMicroBenchmarks-report.csv) | [HTML](results/EntityFrameworkCore.Locking.Benchmarks.Benchmarks.TagScanMicroBenchmarks-report.html) |

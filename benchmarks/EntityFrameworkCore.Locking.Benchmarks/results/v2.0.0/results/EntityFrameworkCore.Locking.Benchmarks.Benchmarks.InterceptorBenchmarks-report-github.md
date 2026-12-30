```

BenchmarkDotNet v0.15.8, macOS 27.3.1 (26C91) [Darwin 27.3.0]
Apple M3 Pro, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a


```
| Method           | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| ShortSql_NoTag   |  6.450 ns | 0.1219 ns | 0.1140 ns |  1.00 |    0.02 |         - |          NA |
| ShortSql_WithTag |  3.183 ns | 0.0328 ns | 0.0291 ns |  0.49 |    0.01 |         - |          NA |
| LongSql_NoTag    | 58.614 ns | 0.9079 ns | 0.7581 ns |  9.09 |    0.19 |         - |          NA |
| LongSql_WithTag  |  2.946 ns | 0.0870 ns | 0.1069 ns |  0.46 |    0.02 |         - |          NA |

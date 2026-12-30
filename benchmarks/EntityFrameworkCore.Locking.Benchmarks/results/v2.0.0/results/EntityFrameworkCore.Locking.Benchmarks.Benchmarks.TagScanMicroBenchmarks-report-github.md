```

BenchmarkDotNet v0.15.8, macOS 27.3.1 (26C91) [Darwin 27.3.0]
Apple M3 Pro, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a


```
| Method                | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| Old_StartsWith_Empty  | 1.1157 ns | 0.0343 ns | 0.0286 ns | 1.1070 ns |  1.00 |    0.03 |         - |          NA |
| New_Contains_Empty    | 0.4213 ns | 0.0373 ns | 0.0484 ns | 0.4210 ns |  0.38 |    0.04 |         - |          NA |
| Old_StartsWith_Single | 2.0536 ns | 0.0695 ns | 0.0650 ns | 2.0467 ns |  1.84 |    0.07 |         - |          NA |
| New_Contains_Single   | 6.5888 ns | 0.1608 ns | 0.2899 ns | 6.5502 ns |  5.91 |    0.29 |         - |          NA |
| Old_StartsWith_Multi  | 3.1376 ns | 0.1044 ns | 0.2927 ns | 3.0501 ns |  2.81 |    0.27 |         - |          NA |
| New_Contains_Multi    | 6.0101 ns | 0.0669 ns | 0.0593 ns | 5.9970 ns |  5.39 |    0.14 |         - |          NA |

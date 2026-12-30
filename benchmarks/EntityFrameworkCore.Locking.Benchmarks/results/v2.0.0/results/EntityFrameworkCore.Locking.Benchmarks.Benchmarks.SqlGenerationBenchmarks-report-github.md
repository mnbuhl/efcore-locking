```

BenchmarkDotNet v0.15.8, macOS 27.3.1 (26C91) [Darwin 27.3.0]
Apple M3 Pro, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a


```
| Method                           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Postgres_NoLock                  | 3.011 μs | 0.0597 μs | 0.1179 μs | 2.977 μs |  1.00 |    0.05 | 0.0305 |   4.19 KB |        1.00 |
| Postgres_ForUpdate               | 5.249 μs | 0.0894 μs | 0.0793 μs | 5.225 μs |  1.75 |    0.07 | 0.0305 |   6.02 KB |        1.44 |
| Postgres_ForUpdate_WithTimeout   | 5.365 μs | 0.1062 μs | 0.1136 μs | 5.380 μs |  1.78 |    0.08 | 0.0305 |   6.05 KB |        1.45 |
| Postgres_ForUpdate_MultipleTags  | 8.685 μs | 0.1652 μs | 0.2261 μs | 8.632 μs |  2.89 |    0.13 | 0.0610 |    9.1 KB |        2.17 |
| MySql_NoLock                     | 3.076 μs | 0.0594 μs | 0.1389 μs | 3.007 μs |  1.02 |    0.06 | 0.0343 |   4.49 KB |        1.07 |
| MySql_ForUpdate                  | 5.215 μs | 0.0610 μs | 0.0541 μs | 5.218 μs |  1.73 |    0.07 | 0.0305 |   6.33 KB |        1.51 |
| MySql_ForUpdate_MultipleTags     | 8.460 μs | 0.1054 μs | 0.0934 μs | 8.456 μs |  2.81 |    0.11 | 0.0610 |   9.41 KB |        2.25 |
| SqlServer_NoLock                 | 2.971 μs | 0.0333 μs | 0.0278 μs | 2.965 μs |  0.99 |    0.04 | 0.0343 |   4.49 KB |        1.07 |
| SqlServer_ForUpdate              | 5.195 μs | 0.0678 μs | 0.0601 μs | 5.197 μs |  1.73 |    0.07 | 0.0305 |   6.33 KB |        1.51 |
| SqlServer_ForUpdate_MultipleTags | 8.412 μs | 0.1251 μs | 0.1170 μs | 8.396 μs |  2.80 |    0.11 | 0.0610 |   9.41 KB |        2.25 |

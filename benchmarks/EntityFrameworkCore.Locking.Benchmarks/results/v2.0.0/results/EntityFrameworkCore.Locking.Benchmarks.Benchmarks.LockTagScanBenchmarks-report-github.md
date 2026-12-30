```

BenchmarkDotNet v0.15.8, macOS 27.3.1 (26C91) [Darwin 27.3.0]
Apple M3 Pro, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 10.0.11 (10.0.11, 10.0.1126.37416), Arm64 RyuJIT armv8.0-a


```
| Method                    | Scenario             | Mean         | Error      | StdDev     | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |--------------------- |-------------:|-----------:|-----------:|------:|--------:|----------:|------------:|
| **Current_FullTextScan**      | **CustomTags_NoLock**    |    **77.952 ns** |  **0.8846 ns** |  **0.7842 ns** |  **1.00** |    **0.01** |         **-** |          **NA** |
| Optimized_LeadingComments | CustomTags_NoLock    |    11.087 ns |  0.1034 ns |  0.0863 ns |  0.14 |    0.00 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **DeclarePrefix**        |     **5.092 ns** |  **0.1262 ns** |  **0.1641 ns** |  **1.00** |    **0.04** |         **-** |          **NA** |
| Optimized_LeadingComments | DeclarePrefix        |     6.683 ns |  0.0531 ns |  0.0496 ns |  1.31 |    0.04 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **DeclarePrefix_NoLock** |    **76.826 ns** |  **0.3472 ns** |  **0.3247 ns** |  **1.00** |    **0.01** |         **-** |          **NA** |
| Optimized_LeadingComments | DeclarePrefix_NoLock |    78.436 ns |  0.7477 ns |  0.6243 ns |  1.02 |    0.01 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **LeadingTag**           |     **2.828 ns** |  **0.0458 ns** |  **0.0382 ns** |  **1.00** |    **0.02** |         **-** |          **NA** |
| Optimized_LeadingComments | LeadingTag           |     1.439 ns |  0.0575 ns |  0.0748 ns |  0.51 |    0.03 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **Long_NoTag**           |    **77.192 ns** |  **1.3634 ns** |  **1.2753 ns** |  **1.00** |    **0.02** |         **-** |          **NA** |
| Optimized_LeadingComments | Long_NoTag           |     1.649 ns |  0.0569 ns |  0.0475 ns |  0.02 |    0.00 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **MultipleTags**         |     **6.213 ns** |  **0.0470 ns** |  **0.0417 ns** |  **1.00** |    **0.01** |         **-** |          **NA** |
| Optimized_LeadingComments | MultipleTags         |    11.235 ns |  0.2412 ns |  0.3536 ns |  1.81 |    0.06 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **Short_NoTag**          |     **5.789 ns** |  **0.1417 ns** |  **0.1792 ns** |  **1.00** |    **0.04** |         **-** |          **NA** |
| Optimized_LeadingComments | Short_NoTag          |     1.669 ns |  0.0632 ns |  0.0865 ns |  0.29 |    0.02 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **TimeoutPrefix**        |     **6.329 ns** |  **0.1467 ns** |  **0.1440 ns** |  **1.00** |    **0.03** |         **-** |          **NA** |
| Optimized_LeadingComments | TimeoutPrefix        |     8.229 ns |  0.1240 ns |  0.0968 ns |  1.30 |    0.03 |         - |          NA |
|                           |                      |              |            |            |       |         |           |             |
| **Current_FullTextScan**      | **VeryLong_NoTag**       | **4,686.966 ns** | **49.9708 ns** | **39.0139 ns** | **1.000** |    **0.01** |         **-** |          **NA** |
| Optimized_LeadingComments | VeryLong_NoTag       |     9.953 ns |  0.0800 ns |  0.0710 ns | 0.002 |    0.00 |         - |          NA |

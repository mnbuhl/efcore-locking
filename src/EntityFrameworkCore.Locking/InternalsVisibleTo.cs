using System.Runtime.CompilerServices;

// Benchmark assemblies
[assembly: InternalsVisibleTo("EntityFrameworkCore.Locking.Benchmarks")]

// Test assemblies
[assembly: InternalsVisibleTo("EntityFrameworkCore.Locking.Tests")]
[assembly: InternalsVisibleTo("EntityFrameworkCore.Locking.PostgreSQL.Tests")]
[assembly: InternalsVisibleTo("EntityFrameworkCore.Locking.MySql.Tests")]
[assembly: InternalsVisibleTo("EntityFrameworkCore.Locking.SqlServer.Tests")]

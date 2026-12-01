using BenchmarkDotNet.Running;

// 用法（一律 Release）：
//   dotnet run -c Release --project test/TaiwanUtilities.Benchmarks -- --filter '*'
//   dotnet run -c Release --project test/TaiwanUtilities.Benchmarks -- --filter '*ZipCode*'
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

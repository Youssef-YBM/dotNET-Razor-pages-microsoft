using BenchmarkDotNet.Running;

// Lancement : dotnet run -c Release -- --filter "*Catalogue*"   ou   --filter "*Panier*"
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

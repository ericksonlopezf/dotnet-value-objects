// Copyright © Erickson Lopez. MIT License.
using BenchmarkDotNet.Running;

namespace EricksonLopez.ValueObjects.Benchmarks;

/// <summary>
/// Provides the entry point for the value objects benchmarks application.
/// </summary>
public static class Program
{
    /// <summary>
    /// Executes the value object benchmarks suite from the command line.
    /// </summary>
    /// <param name="args">The command-line arguments passed to the benchmark runner.</param>
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

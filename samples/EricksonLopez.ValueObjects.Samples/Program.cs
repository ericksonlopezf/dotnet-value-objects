// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using EricksonLopez.ValueObjects.Samples.Levels;

namespace EricksonLopez.ValueObjects.Samples;

/// <summary>
/// Dual-mode console entry point supporting automated non-interactive CI runs (<c>--all</c> / <c>-a</c>)
/// and interactive level selection when attached to a terminal.
/// </summary>
public static class Program
{
    /// <summary>Executes the showcase runner.</summary>
    public static async Task<int> Main(string[] args)
    {
        ILevel[] levels =
        [
            new Level00_Conceptual(),
            new Level01_QuickStart(),
            new Level02_ConfigurationAndPipelines(),
            new Level03_RealWorldUseCases(),
            new Level04_MultiCountryFiscalDomains(),
            new Level05_HighThroughputProcessing(),
            new Level06_ErrorHandlingAndValidation(),
            new Level07_ZeroAllocationAot(),
            new Level08_CustomValueObjects(),
            new Level09_PersistenceAndSerialization(),
            new Level10_EnterpriseDddPatterns(),
            new Level11_ComprehensiveApiCoverageDemo()
        ];

        bool runAll = args.Length > 0 &&
            (string.Equals(args[0], "--all", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(args[0], "-a", StringComparison.OrdinalIgnoreCase));

        if (runAll || Console.IsInputRedirected)
        {
            return await RunAllLevelsAsync(levels);
        }

        while (true)
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }

            PrintBanner();
            Console.WriteLine("Select a showcase level to execute:");
            foreach (ILevel level in levels)
            {
                Console.WriteLine($"  [{level.LevelNumber:D2}] {level.Title}");
            }

            Console.WriteLine("  [A]  Run ALL levels sequentially");
            Console.WriteLine("  [Q]  Quit");
            Console.Write("\nChoice: ");

            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input) || string.Equals(input, "Q", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(input, "A", StringComparison.OrdinalIgnoreCase))
            {
                int exitCode = await RunAllLevelsAsync(levels);
                Console.WriteLine("\nPress Enter to return to menu...");
                Console.ReadLine();
                if (exitCode != 0)
                {
                    return exitCode;
                }

                continue;
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int choice))
            {
                ILevel? selected = null;
                foreach (ILevel level in levels)
                {
                    if (level.LevelNumber == choice)
                    {
                        selected = level;
                        break;
                    }
                }

                if (selected is not null)
                {
                    try
                    {
                        await selected.RunAsync();
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"[ERROR] Level {selected.LevelNumber:D2} failed: {ex.Message}");
                        return 1;
                    }

                    Console.WriteLine("\nPress Enter to return to menu...");
                    Console.ReadLine();
                    continue;
                }
            }

            Console.WriteLine("Invalid selection. Press Enter to retry...");
            Console.ReadLine();
        }
    }

    private static async Task<int> RunAllLevelsAsync(ILevel[] levels)
    {
        PrintBanner();
        Console.WriteLine("Executing progressive learning showcase (Levels 00 through 11)...\n");

        var totalWatch = Stopwatch.StartNew();
        foreach (ILevel level in levels)
        {
            var levelWatch = Stopwatch.StartNew();
            try
            {
                await level.RunAsync();
                levelWatch.Stop();
                Console.WriteLine($"[Level {level.LevelNumber:D2} completed in {levelWatch.ElapsedMilliseconds} ms]");
            }
            catch (Exception ex)
            {
                levelWatch.Stop();
                Console.Error.WriteLine($"[ERROR] Level {level.LevelNumber:D2} ({level.Title}) failed: {ex}");
                return 1;
            }
        }

        totalWatch.Stop();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine($" ALL SHOWCASE LEVELS (00 THROUGH 11) EXECUTED SUCCESSFULLY IN {totalWatch.ElapsedMilliseconds} ms.");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();
        return 0;
    }

    private static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("""
            ===============================================================================
               ERICKSONLOPEZ.VALUEOBJECTS - OFFICIAL SHOWCASE & REFERENCE RUNTIME
            ===============================================================================
            """);
        Console.ResetColor();
    }
}

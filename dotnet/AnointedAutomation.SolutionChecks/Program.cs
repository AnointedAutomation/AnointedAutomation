// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.Build.Locator;

namespace AnointedAutomation.SolutionChecks;

/// <summary>The command line entry point of the solution duplicate code checker.</summary>
internal static class Program
{
    /// <summary>Checks a solution for duplicated code.</summary>
    /// <param name="args">The solution path and the build configuration.</param>
    /// <returns>The exit code; 2 when the arguments are wrong.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
        {
            Console.Error.WriteLine("Usage: aa-solution <solution> <configuration>");
            return 2;
        }

        MSBuildLocator.RegisterDefaults();
        return Scanner.Run(Path.GetFullPath(args[0]), args[1]);
    }
}

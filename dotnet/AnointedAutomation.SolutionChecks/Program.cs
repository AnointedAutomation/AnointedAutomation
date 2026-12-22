// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.Build.Locator;

namespace AnointedAutomation.SolutionChecks;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 3)
        {
            Console.Error.WriteLine("Usage: aa-solution <solution> [configuration] [baseline]");
            return 2;
        }

        MSBuildLocator.RegisterDefaults();
        string configuration = args.Length >= 2 ? args[1] : "Debug";
        string[] baseline = args.Length == 3 ? File.ReadAllLines(args[2]) : [];
        return Scanner.Run(Path.GetFullPath(args[0]), configuration, baseline);
    }
}

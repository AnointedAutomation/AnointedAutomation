// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>The entry point of the <c>anointed-adgrants</c> dotnet tool.</summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                return AdGrantsCli.Run(args, Console.Out, Console.Error);
            }
            catch (AdGrantsFormatException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 2;
            }
            catch (InvalidOperationException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 2;
            }
        }
    }
}

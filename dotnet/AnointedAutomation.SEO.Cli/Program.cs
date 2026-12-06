// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;

namespace AnointedAutomation.SEO.Cli
{
    /// <summary>The entry point of the <c>anointed-seo</c> dotnet tool.</summary>
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
        {
            return await SeoCli.RunAsync(args, Console.Out, Console.Error).ConfigureAwait(false);
        }
    }
}

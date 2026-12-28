// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.ETL.Cli.Tests
{
    /// <summary>Shared test filesystem helpers.</summary>
    internal static class TestFiles
    {
        /// <summary>Creates a unique temporary directory for one test.</summary>
        /// <returns>The directory path.</returns>
        public static string TempDir()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}

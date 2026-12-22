// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    internal static class FixturePaths
    {
        /// <summary>Finds the repository root from the path of this source file.</summary>
        /// <param name="sourceFile">The path the compiler recorded for this file.</param>
        /// <returns>The repository root.</returns>
        /// <exception cref="InvalidOperationException">The source path has no directory.</exception>
        internal static string RepositoryRoot([CallerFilePath] string sourceFile = "")
        {
            string? directory = Path.GetDirectoryName(sourceFile);
            if (directory == null)
            {
                throw new InvalidOperationException("The test source file has no directory, so the repository root cannot be found.");
            }

            return Path.GetFullPath(Path.Combine(directory, "..", ".."));
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Locates shipped column map files in the test output.</summary>
    internal static class ColumnMapLocator
    {
        /// <summary>Finds a column map file copied to the test output.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>The full path.</returns>
        public static string Find(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "ExportColumnMaps", fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The column map file '" + fileName + "' was not copied to the test output.");
            }

            return path;
        }
    }
}

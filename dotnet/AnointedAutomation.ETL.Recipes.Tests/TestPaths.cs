// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>
    /// Locates the synthetic fixture files and creates isolated temporary directories for tests.
    /// </summary>
    internal static class TestPaths
    {
        public static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "anointed-etl-recipes-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        public static string FixturesDirectory()
        {
            string? directory = AppContext.BaseDirectory;
            while (directory != null && !Directory.Exists(Path.Combine(directory, "fixtures", "etl-recipes")))
            {
                directory = Path.GetDirectoryName(directory);
            }

            if (directory == null)
            {
                throw new InvalidOperationException("The fixtures/etl-recipes directory was not found above the test output directory.");
            }

            return Path.Combine(directory, "fixtures", "etl-recipes");
        }

        public static string RecipesDirectory()
        {
            return Path.Combine(FixturesDirectory(), "recipes");
        }
    }
}

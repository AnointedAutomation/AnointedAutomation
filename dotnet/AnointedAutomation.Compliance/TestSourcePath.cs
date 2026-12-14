// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Tells whether a path holds test code, which is a harness rather than product behaviour: a test that asserts a
    /// throw should never have to write the product log, and a test fixture may write the very pattern a check prohibits.
    /// </summary>
    internal static class TestSourcePath
    {
        /// <summary>
        /// The directory names that hold test harnesses rather than product source.
        /// </summary>
        private static readonly string[] TestDirectoryNames = { "test", "tests", "testdata", "__tests__", "spec", "specs" };

        /// <summary>
        /// Tells whether a path holds test code: a directory named for tests, or a project whose name ends in
        /// <c>.Tests</c> or <c>.Test</c>, is one.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the path is test code.</returns>
        public static bool IsTestSource(string path)
        {
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                string name = segments[i];
                foreach (string test in TestDirectoryNames)
                {
                    if (string.Equals(name, test, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                if (name.EndsWith(".tests", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".test", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

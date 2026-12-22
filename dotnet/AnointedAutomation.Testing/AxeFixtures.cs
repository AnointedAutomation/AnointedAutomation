// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Testing
{
    internal static class AxeFixtures
    {
        /// <summary>Finds one axe fixture in the test output.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The path.</returns>
        /// <exception cref="InvalidOperationException">The build did not copy the fixture.</exception>
        internal static string Fixture(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "fixtures", "axe", name);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The axe fixture was not copied to the test output: " + path);
            }

            return path;
        }
    }
}

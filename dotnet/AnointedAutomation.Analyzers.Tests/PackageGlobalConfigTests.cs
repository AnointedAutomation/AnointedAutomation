// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the shipped global analyzer config turns off every third-party rule the package replaces and enables
    /// each Microsoft rule that replaces it, at global_level 1000 so a consumer's own global config cannot override it.
    /// </summary>
    public class PackageGlobalConfigTests
    {
        /// <summary>
        /// Proves each third-party rule the package replaces is switched off, so a rule cannot be reported twice.
        /// </summary>
        [Fact]
        public void GlobalConfig_TurnsOffReplacedThirdPartyIds()
        {
            Dictionary<string, string> options = ReadGlobalConfig();

            string[] replaced = new[] { "S107", "S1172", "S1144", "S1481", "S1854", "S4487", "RCS1213", "RCS1163", "MA0046" };
            foreach (string id in replaced)
            {
                Assert.True(options.TryGetValue("dotnet_diagnostic." + id + ".severity", out string? severity), "Missing severity for " + id + ".");
                Assert.Equal("none", severity);
            }
        }

        /// <summary>
        /// Proves each Microsoft rule that replaces a third-party rule is enabled as an error, including all
        /// parameters for unused-parameter detection and the whole API surface for event handler delegates.
        /// </summary>
        [Fact]
        public void GlobalConfig_EnablesMicrosoftReplacementsAsError()
        {
            Dictionary<string, string> options = ReadGlobalConfig();

            string[] replacements = new[] { "IDE0051", "IDE0052", "IDE0059", "IDE0060", "CA1003" };
            foreach (string id in replacements)
            {
                Assert.True(options.TryGetValue("dotnet_diagnostic." + id + ".severity", out string? severity), "Missing severity for " + id + ".");
                Assert.Equal("error", severity);
            }

            Assert.Equal("all", options["dotnet_code_quality_unused_parameters"]);
            Assert.Equal("all", options["dotnet_code_quality.CA1003.api_surface"]);
        }

        /// <summary>
        /// Proves the config is a global analyzer config at global_level 1000, so it beats a consumer's own global
        /// config at the default level.
        /// </summary>
        [Fact]
        public void GlobalConfig_KeepsLevel1000()
        {
            Dictionary<string, string> options = ReadGlobalConfig();

            Assert.Equal("true", options["is_global"]);
            Assert.Equal("1000", options["global_level"]);
        }

        /// <summary>
        /// Reads the shipped global analyzer config from the source tree and parses its <c>key = value</c> lines.
        /// </summary>
        /// <returns>The option values by key.</returns>
        private static Dictionary<string, string> ReadGlobalConfig()
        {
            string path = Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "AnointedAutomation.Analyzers", "build", "AnointedAutomation.Analyzers.globalconfig");
            Dictionary<string, string> options = new Dictionary<string, string>();
            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                int separator = line.IndexOf('=');
                Assert.True(separator > 0, "Line has no key = value: " + line);
                string key = line.Substring(0, separator).Trim();
                string value = line.Substring(separator + 1).Trim();
                Assert.False(options.ContainsKey(key), "Duplicate key: " + key);
                options[key] = value;
            }

            return options;
        }

        /// <summary>The compile-time path of this file, so the test can find the source tree.</summary>
        /// <param name="path">The compiler supplies the path of this file.</param>
        /// <returns>The path of this file.</returns>
        private static string ThisFile([CallerFilePath] string path = "")
        {
            return path;
        }
    }
}

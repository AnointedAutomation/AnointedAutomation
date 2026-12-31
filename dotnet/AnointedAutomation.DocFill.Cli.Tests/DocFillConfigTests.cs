// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers reading the configuration.
    /// </summary>
    public class DocFillConfigTests
    {
        /// <summary>
        /// Proves a missing key is refused by name instead of getting a default.
        /// </summary>
        [Fact]
        public void Load_MissingModel_ThrowsNamingModel()
        {
            string folder = DocItems.TemporaryFolder();
            try
            {
                string path = Path.Combine(folder, "docfill.json");
                File.WriteAllText(path, "{\"maxTokens\":1}");

                DocFillConfigException error = Assert.Throws<DocFillConfigException>(() => DocFillConfig.Load(path));

                Assert.Contains("'model'", error.Message, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for <see cref="CollectorContext"/>: file lookup, path normalisation and a missing name.
    /// </summary>
    public class CollectorContextTests : IDisposable
    {
        /// <summary>
        /// The throwaway checkout every test in this class builds.
        /// </summary>
        private readonly string Root;

        /// <summary>
        /// Creates a unique empty directory under the temp path.
        /// </summary>
        public CollectorContextTests()
        {
            Root = Path.Combine(Path.GetTempPath(), "aa-compliance-context-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        /// <summary>
        /// Removes the throwaway checkout.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        [Fact]
        /// <summary>
        /// Verifies that a nested file is found whatever the case and comes back with forward slashes.
        /// </summary>
        public void FindFiles_NestedFileDifferentCase_ReturnsForwardSlashRelativePath()
        {
            string nested = Path.Combine(Root, "docs", "licenses");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "License.MD"), "MIT");

            CollectorContext context = new CollectorContext(Root);
            IReadOnlyList<string> matches = context.FindFiles("license.md");

            Assert.Single(matches);
            Assert.Equal("docs/licenses/License.MD", matches[0]);
            Assert.DoesNotContain("\\", matches[0]);
        }

        [Fact]
        /// <summary>
        /// Verifies that a name that is not in the checkout returns an empty list instead of throwing.
        /// </summary>
        public void FindFiles_UnknownName_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "README.md"), "readme");

            CollectorContext context = new CollectorContext(Root);
            IReadOnlyList<string> matches = context.FindFiles("LICENSE", "LICENSE.md", "LICENSE.txt");

            Assert.Empty(matches);
        }

        [Fact]
        /// <summary>
        /// Verifies that the root drops a trailing slash and converts backslashes.
        /// </summary>
        public void RootPath_TrailingSlashAndBackslashes_AreNormalised()
        {
            string normalizedRoot = Root.Replace('\\', '/');

            CollectorContext trailing = new CollectorContext(Root + "/");
            CollectorContext mixed = new CollectorContext(Root + "\\docs\\");

            Assert.Equal(normalizedRoot, trailing.RootPath);
            Assert.Equal(normalizedRoot + "/docs", mixed.RootPath);
            Assert.DoesNotContain("\\", mixed.RootPath);
        }
    }
}

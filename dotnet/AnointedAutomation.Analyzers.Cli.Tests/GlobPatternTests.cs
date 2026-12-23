// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the exclude globs: <c>**</c> crosses folders, <c>*</c> stays in one, and a bare file name matches at any
    /// depth so <c>--exclude *.g.cs</c> is enough.
    /// </summary>
    public class GlobPatternTests
    {

        /// <summary>
        /// Proves a pattern without a slash also matches a file name at any depth, so a short exclude still works.
        /// </summary>
        [Fact]
        public void BareFileName_MatchesAtAnyDepth()
        {
            GlobPattern pattern = GlobPattern.Parse("*.g.cs");

            Assert.True(pattern.IsMatch("Report.g.cs"));
            Assert.True(pattern.IsMatch("src/Nested/Report.g.cs"));
            Assert.False(pattern.IsMatch("Report.cs"));
        }
        /// <summary>
        /// Proves a double star crosses folders.
        /// </summary>
        [Fact]
        public void DoubleStar_CrossesFolders()
        {
            GlobPattern pattern = GlobPattern.Parse("**/Generated/*.g.cs");

            Assert.True(pattern.IsMatch("src/Generated/Report.g.cs"));
            Assert.True(pattern.IsMatch("Generated/Report.g.cs"));
            Assert.False(pattern.IsMatch("src/Report.g.cs"));
        }

        /// <summary>
        /// Proves a single star stays inside one folder.
        /// </summary>
        [Fact]
        public void Star_StaysInOneFolder()
        {
            GlobPattern pattern = GlobPattern.Parse("src/*.cs");

            Assert.True(pattern.IsMatch("src/Program.cs"));
            Assert.False(pattern.IsMatch("src/Nested/Program.cs"));
        }
    }
}

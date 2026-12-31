// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Scans the SampleProject fixture, and covers each way a scan can fail.
    /// </summary>
    public class DocScannerTests
    {
        /// <summary>
        /// Proves a project that does not load fails the scan instead of reporting no work.
        /// </summary>
        [Fact]
        public async Task Scan_BrokenProject_Throws()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".csproj");
            await File.WriteAllTextAsync(path, "not a project");
            try
            {
                await Assert.ThrowsAnyAsync<Exception>(() => new DocScanner().Scan(path, CancellationToken.None));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Proves a cancelled scan stops as cancelled.
        /// </summary>
        [Fact]
        public async Task Scan_Cancelled_Throws()
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new DocScanner().Scan(Fixtures.SampleProject(), new CancellationToken(true)));
        }

        /// <summary>
        /// Proves only the undocumented and blank members are listed, with their lines and needed tags: once each although the
        /// project has two target frameworks, a partial type with one documented part not at all, and one with none once.
        /// </summary>
        [Fact]
        public async Task Scan_SampleProject_FindsExactItems()
        {
            IReadOnlyList<DocFileWork> files = await new DocScanner().Scan(Fixtures.SampleProject(), CancellationToken.None);

            string[] items = files
                .SelectMany(file => file.Items)
                .Select(item => Path.GetFileName(item.FilePath) + ":" + item.Line + " " + item.DocId + " " + string.Join(",", item.NeededTags))
                .ToArray();
            Assert.Equal(
                new[]
                {
                    "Blank.cs:10 M:SampleProject.Blank.Negate(System.Int32) summary,param:value,returns",
                    "Parts.cs:10 T:SampleProject.Bare summary",
                    "Undocumented.cs:5 T:SampleProject.Undocumented summary",
                    "Undocumented.cs:7 M:SampleProject.Undocumented.Echo``1(``0) summary,typeparam:T,param:value,returns"
                },
                items);
        }

        /// <summary>
        /// Proves generated files and build output are left alone.
        /// </summary>
        [Fact]
        public async Task Scan_SkipsGeneratedAndObj()
        {
            IReadOnlyList<DocFileWork> files = await new DocScanner().Scan(Fixtures.SampleProject(), CancellationToken.None);

            Assert.DoesNotContain(files, file => file.FilePath.EndsWith(".g.cs", StringComparison.Ordinal));
            Assert.DoesNotContain(files, file => file.FilePath.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
            string root = Path.GetTempPath();
            Assert.True(DocScanner.IsBuildOutput(root, Path.Combine(root, "obj", "A.cs")));
            Assert.True(DocScanner.IsBuildOutput(root, Path.Combine(root, "bin", "Debug", "A.cs")));
            Assert.False(DocScanner.IsBuildOutput(root, Path.Combine(root, "Objects", "bin.cs")));
        }

        /// <summary>
        /// Proves a step that runs out of time ends as a scan failure.
        /// </summary>
        [Fact]
        public async Task Scan_Timeout_Throws()
        {
            DocScanException thrown = await Assert.ThrowsAsync<DocScanException>(
                () => new DocScanner(TimeSpan.Zero).Scan(Fixtures.SampleProject(), CancellationToken.None));

            Assert.Contains("timed out", thrown.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a file that is not a solution or project is refused.
        /// </summary>
        [Fact]
        public async Task Scan_WrongExtension_Throws()
        {
            await Assert.ThrowsAsync<DocScanException>(() => new DocScanner().Scan("notes.txt", CancellationToken.None));
        }

        /// <summary>
        /// Proves a load with a failure ends the scan and names every failure.
        /// </summary>
        [Fact]
        public void ThrowIfIncomplete_Failures_Throws()
        {
            DocScanException thrown = Assert.Throws<DocScanException>(
                () => DocScanner.ThrowIfIncomplete("A.csproj", new[] { "first", "second" }));

            Assert.Equal("'A.csproj' did not load completely: first | second", thrown.Message);
        }

        /// <summary>
        /// Proves a load without failures goes on.
        /// </summary>
        [Fact]
        public void ThrowIfIncomplete_NoFailures_Returns()
        {
            Assert.Null(Record.Exception(() => DocScanner.ThrowIfIncomplete("A.csproj", Array.Empty<string>())));
        }
    }

    /// <summary>
    /// Finds the fixture projects next to the test sources.
    /// </summary>
    internal static class Fixtures
    {
        /// <summary>
        /// Gets the SampleProject fixture.
        /// </summary>
        /// <param name="sourceFile">Filled by the compiler with this file's path.</param>
        /// <returns>The project file path.</returns>
        public static string SampleProject([CallerFilePath] string sourceFile = "")
        {
            string? directory = Path.GetDirectoryName(sourceFile);
            Assert.NotNull(directory);
            return Path.Combine(directory, "fixtures", "SampleProject", "SampleProject.csproj");
        }
    }
}

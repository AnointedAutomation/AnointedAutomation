// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Compliance.Cli;
using AnointedAutomation.Utility.CommandLine;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Covers exclude globs, the configurable file limit, the bounded text cache and the scope listed in reports.
    /// </summary>
    public sealed class ScanScopeTests : IDisposable
    {
        /// <summary>
        /// The throwaway checkout of one test.
        /// </summary>
        private readonly string root;

        /// <summary>
        /// Creates the throwaway checkout.
        /// </summary>
        public ScanScopeTests()
        {
            root = Path.Combine(Path.GetTempPath(), "aa-scope-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
        }

        /// <summary>
        /// The CLI fails fast with a usage error on a bad <c>--max-files</c> or <c>--exclude</c> value.
        /// </summary>
        [Theory]
        [InlineData("--max-files", "0")]
        [InlineData("--max-files", "-5")]
        [InlineData("--max-files", "lots")]
        [InlineData("--exclude", "../outside")]
        [InlineData("--exclude", " ")]
        public void Cli_BadScopeValue_IsUsageError(string option, string value)
        {
            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "soc2", "--path", ".", option, value }, out _, out string? error));
            Assert.Contains(option, error, StringComparison.Ordinal);
        }

        /// <summary>
        /// The CLI takes repeated <c>--exclude</c> and a <c>--max-files</c> limit, and both reports list every excluded
        /// path, the globs and the limit.
        /// </summary>
        [Fact]
        public void Cli_ExcludeAndMaxFiles_ListScopeInJsonAndSarif()
        {
            Write("src/App.cs", "class App {}");
            Write("legacy/Old.cs", "x");
            Write("tools/gen/Out.cs", "x");
            string json = Path.Combine(root, "out", "run.json");
            string sarif = Path.Combine(root, "out", "run.sarif");
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int exitCode = ComplianceCli.Run(
                new[]
                {
                    "run", "--framework", "soc2", "--path", root, "--exclude", "legacy/", "--exclude", "tools/**/gen",
                    "--exclude", "out", "--max-files", "50", "--json", json, "--sarif", sarif, "--fail-on", "none"
                },
                output,
                error);

            Assert.True(exitCode == 0, error.ToString());
            ComplianceRun run = ComplianceJson.Deserialize(File.ReadAllText(json));
            ScanScope scope = Assert.IsType<ScanScope>(run.Scope);
            Assert.Contains("legacy/", scope.ExcludedPaths);
            Assert.Contains("tools/gen/", scope.ExcludedPaths);
            Assert.Contains("tools/**/gen", scope.ExcludePatterns);
            Assert.Equal(50, scope.maxScannedFiles);

            JObject log = JObject.Parse(File.ReadAllText(sarif));
            JToken properties = log["runs"]![0]!["properties"]!;
            Assert.True(properties.Value<bool>("scanScopeRecorded"));
            Assert.Contains("legacy/", properties["excludedPaths"]!.ToObject<string[]>()!);
            Assert.Equal(50, properties.Value<int>("maxScannedFiles"));
            Assert.NotNull(properties["unreadableFiles"]);
            Assert.Contains("excluded path(s)", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// The CLI turns a checkout over the limit into a clear failed audit, not a partial report.
        /// </summary>
        [Fact]
        public void Cli_OverTheLimit_FailsWithClearError()
        {
            Write("src/a.cs", "x");
            Write("src/b.cs", "x");
            StringWriter error = new StringWriter();

            int exitCode = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", root, "--max-files", "1" },
                new StringWriter(),
                error);

            Assert.Equal(ExitCodes.UsageError, exitCode);
            Assert.Contains("--max-files", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Removes the throwaway checkout.
        /// </summary>
        public void Dispose()
        {
            Directory.Delete(root, true);
        }

        /// <summary>
        /// A walk skips what a glob matches and records it: a folder once with a trailing slash, a file by its path.
        /// </summary>
        [Fact]
        public void FindFiles_ExcludedPaths_AreSkippedAndRecorded()
        {
            Write("src/App.cs", "x");
            Write("legacy/Old.cs", "x");
            Write("legacy/deep/Older.cs", "x");
            Write("node_modules/pkg/index.js", "x");
            Write("web/app.min.js", "x");
            Write("web/app.js", "x");
            CollectorContext context = new CollectorContext(root, new ScanOptions(new[] { "legacy" }, 100, 1000));

            Assert.Equal(new[] { "src/App.cs", "web/app.js" }, context.FindFilesWithExtensions(".cs", ".js"));
            Assert.Equal(new[] { "legacy/", "node_modules/", "web/app.min.js" }, context.ExcludedPaths);
        }

        /// <summary>
        /// The compliance tool's own folders, which a walk never reports, are listed as excluded rather than hidden.
        /// </summary>
        [Fact]
        public void FindFiles_OwnProjectFolders_AreRecorded()
        {
            Write("src/App.cs", "x");
            Write("dotnet/AnointedAutomation.Compliance/Detector.cs", "x");
            CollectorContext context = new CollectorContext(root);

            Assert.Equal(new[] { "src/App.cs" }, context.FindFilesWithExtensions(".cs"));
            Assert.Equal(new[] { "dotnet/AnointedAutomation.Compliance/" }, context.ExcludedPaths);
        }

        /// <summary>
        /// A blank glob, one that names the whole checkout, or one that climbs out of it is refused, never ignored.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("/")]
        [InlineData("./")]
        [InlineData("../secrets")]
        [InlineData("a/../../b")]
        public void PathGlob_InvalidPattern_Throws(string pattern)
        {
            Assert.Throws<ArgumentException>(() => new PathGlob(pattern));
        }

        /// <summary>
        /// Globs follow the documented rules: a bare name at any depth, <c>*</c> within a segment, <c>**</c> across
        /// segments, a trailing slash for folders only, and case is ignored.
        /// </summary>
        [Theory]
        [InlineData("generated", "src/generated", true, true)]
        [InlineData("generated", "generated.cs", false, false)]
        [InlineData("generated/", "a/generated", false, false)]
        [InlineData("generated/", "a/Generated", true, true)]
        [InlineData("**/*.min.js", "web/lib/app.min.js", false, true)]
        [InlineData("**/*.min.js", "app.min.js", false, true)]
        [InlineData("src/*.cs", "src/a.cs", false, true)]
        [InlineData("src/*.cs", "src/x/a.cs", false, false)]
        [InlineData("src/**/fixtures", "src/a/b/fixtures", true, true)]
        [InlineData("./docs/api/", "docs/api", true, true)]
        [InlineData("f?.txt", "f1.txt", false, true)]
        [InlineData("f?.txt", "f10.txt", false, false)]
        public void PathGlob_Matches(string pattern, string path, bool isDirectory, bool expected)
        {
            Assert.Equal(expected, new PathGlob(pattern).IsMatch(path, isDirectory));
        }

        /// <summary>
        /// A collector that meets an unreadable file fails rather than passing, and the run lists the file in the scope,
        /// the JSON and the SARIF run properties.
        /// </summary>
        [Fact]
        public void Run_UnreadableFile_FailsControlAndIsReportedInJsonAndSarif()
        {
            Write("src/gone.cs", "x");
            CollectorContext context = new CollectorContext(root);
            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);
            File.Delete(Path.Combine(root, "src", "gone.cs"));
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new TextReadingCollector(scan) };

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Equal(ControlStatus.Fail, run.Controls[0].status);
            ScanScope scope = Assert.IsType<ScanScope>(run.Scope);
            Assert.Equal(new[] { "src/gone.cs" }, scope.UnreadableFiles);

            ComplianceRun roundTripped = ComplianceJson.Deserialize(ComplianceJson.Serialize(run));
            ScanScope roundTrippedScope = Assert.IsType<ScanScope>(roundTripped.Scope);
            Assert.Equal(new[] { "src/gone.cs" }, roundTrippedScope.UnreadableFiles);

            JObject log = JObject.Parse(SarifExport.ToSarif(run));
            JArray runs = Assert.IsType<JArray>(log["runs"]);
            JObject properties = Assert.IsType<JObject>(runs[0]["properties"]);
            JArray unreadable = Assert.IsType<JArray>(properties["unreadableFiles"]);
            Assert.Equal(new[] { "src/gone.cs" }, unreadable.ToObject<string[]>());
        }

        /// <summary>
        /// Extra globs add to the defaults without duplicates, and the defaults skip only generated and vendored folders.
        /// </summary>
        [Fact]
        public void ScanOptions_ExtraGlobs_AddToDefaults()
        {
            ScanOptions options = new ScanOptions(new[] { "legacy/", "node_modules/" }, 5, 5);

            Assert.Equal(ScanOptions.DefaultExcludePatterns.Count + 1, options.ExcludePatterns.Count);
            Assert.Equal("legacy/", options.ExcludePatterns[options.ExcludePatterns.Count - 1]);
            Assert.True(options.IsExcluded("a/node_modules", true));
            Assert.False(options.IsExcluded("src", true));
            Assert.False(options.IsExcluded("src/Program.cs", false));
        }

        /// <summary>
        /// Limits below one are refused with a clear error.
        /// </summary>
        [Fact]
        public void ScanOptions_NonPositiveLimits_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScanOptions(Array.Empty<string>(), 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScanOptions(Array.Empty<string>(), 1, 0));
            Assert.Throws<ArgumentNullException>(() => new ScanOptions(null!, 1, 1));
        }

        /// <summary>
        /// A scope that is inconsistent fails run validation instead of being written.
        /// </summary>
        [Fact]
        public void ScanScope_Invalid_FailsValidation()
        {
            Assert.Throws<InvalidOperationException>(() => new ScanScope { maxScannedFiles = 0 }.Validate());
            Assert.Throws<InvalidOperationException>(() => new ScanScope { maxScannedFiles = 1, ExcludedPaths = null! }.Validate());
            Assert.Throws<InvalidOperationException>(() => new ScanScope { maxScannedFiles = 1, OversizedFiles = { " " } }.Validate());
            Assert.Throws<InvalidOperationException>(() => new ScanScope { maxScannedFiles = 1, UnreadableFiles = null! }.Validate());
            new ScanScope { maxScannedFiles = 1 }.Validate();
        }

        /// <summary>
        /// An admitted file whose read fails throws and is listed as unreadable, never scanned as empty text.
        /// </summary>
        [Fact]
        public void Scan_FileUnreadableAfterAdmission_IsListed()
        {
            Write("src/App.cs", "token");
            Write("src/Gone.cs", "token");
            CollectorContext context = new CollectorContext(root);
            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);
            File.Delete(Path.Combine(root, "src", "Gone.cs"));

            foreach (ScannedFile file in scan.Files)
            {
                if (string.Equals(file.Path, "src/Gone.cs", StringComparison.Ordinal))
                {
                    UnreadableFileException thrown = Assert.Throws<UnreadableFileException>(() => file.Text);
                    Assert.Equal("src/Gone.cs", thrown.RelativePath);
                }
                else
                {
                    Assert.Equal("token", file.Text);
                }
            }

            ScanScope scope = context.SnapshotScope();
            Assert.Equal(new[] { "src/Gone.cs" }, scope.UnreadableFiles);
            scope.Validate();
        }

        /// <summary>
        /// Writes a file under the throwaway checkout.
        /// </summary>
        /// <param name="relativePath">The path relative to the checkout.</param>
        /// <param name="text">The contents.</param>
        /// <summary>
        /// A file that exists but cannot be opened is kept out of the scan and listed as unreadable, never scanned as
        /// empty text.
        /// </summary>
        [Fact]
        public void Scan_LockedFile_IsListedAsUnreadableAndNotScanned()
        {
            Write("src/open.cs", "x");
            Write("src/locked.cs", "password = \"hunter2\"");
            CollectorContext context = new CollectorContext(root);

            using (FileStream holder = new FileStream(Path.Combine(root, "src", "locked.cs"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                SharedEvidenceScan scan = SharedEvidenceScan.Load(context);

                Assert.Single(scan.Files);
                Assert.Equal("src/open.cs", scan.Files[0].Path);
            }

            Assert.Equal(new[] { "src/locked.cs" }, context.SnapshotScope().UnreadableFiles);
        }

        /// <summary>
        /// A file too large to read is not dropped silently: it is listed as oversized in the scope.
        /// </summary>
        [Fact]
        public void Scan_OversizedFile_IsListed()
        {
            Write("src/small.cs", "x");
            Write("src/huge.json", new string('a', (int)CollectorContext.MaxTextFileBytes + 1));
            CollectorContext context = new CollectorContext(root);

            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);

            Assert.Single(scan.Files);
            Assert.Equal(new[] { "src/huge.json" }, context.SnapshotScope().OversizedFiles);
        }

        /// <summary>
        /// A scan reads text on demand through a cache that never holds more than its budget, and still sees every
        /// file's text.
        /// </summary>
        [Fact]
        public void Scan_TextCache_StaysWithinBudget()
        {
            for (int i = 0; i < 20; i++)
            {
                Write("src/f" + i + ".cs", new string('a', 100) + " token" + i);
            }

            // 20 files of about 110 chars (220 bytes each) against a 600 byte budget: at most two are held at once.
            CollectorContext context = new CollectorContext(root, new ScanOptions(Array.Empty<string>(), 100, 600));
            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);

            Assert.Equal(0, context.TextCache.Reads);
            Assert.Equal(20, scan.Files.Count);
            for (int i = 0; i < 20; i++)
            {
                Assert.NotNull(scan.FirstFileContaining("token" + i));
            }

            ScannedTextCache cache = context.TextCache;
            Assert.InRange(cache.HeldBytes, 1, 600);
        }

        private void Write(string relativePath, string text)
        {
            string path = Path.Combine(root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        /// <summary>
        /// Reads the text of every scanned file and passes, so a test sees whether an unreadable file fails it instead.
        /// </summary>
        private sealed class TextReadingCollector : IComplianceCollector
        {
            /// <summary>
            /// The scan whose files are read.
            /// </summary>
            private readonly SharedEvidenceScan scan;

            /// <summary>
            /// Creates the collector.
            /// </summary>
            /// <param name="scan">The scan whose files are read.</param>
            public TextReadingCollector(SharedEvidenceScan scan)
            {
                this.scan = scan;
            }

            /// <inheritdoc/>
            public string ControlId => "TEST-READ-ALL";

            /// <inheritdoc/>
            public ControlResult Collect(CollectorContext context)
            {
                long characters = 0;
                foreach (ScannedFile file in scan.Files)
                {
                    characters += file.Text.Length;
                }

                return new ControlResult { ControlId = ControlId, Title = "Reads " + characters + " characters", status = ControlStatus.Pass };
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Cli.Tests
{
    public sealed class AdGrantsCliTests
    {
        /// <summary>The folder with the eight exports of the fixture account, which holds one error and one warning.</summary>
        private static string AccountDirectory
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Fixtures", "cli-account"); }
        }

        /// <summary>Runs the tool and captures what it writes.</summary>
        /// <param name="args">The command line.</param>
        /// <param name="output">The standard output of the run.</param>
        /// <param name="error">The standard error of the run.</param>
        /// <returns>The exit code.</returns>
        private static int Run(string[] args, out string output, out string error)
        {
            StringWriter stdout = new StringWriter();
            StringWriter stderr = new StringWriter();
            int code = Program.Run(args, stdout, stderr);
            output = stdout.ToString();
            error = stderr.ToString();
            return code;
        }

        /// <summary>
        /// Proves whether this process can read a file that allows nobody to read it. A root account can, because it
        /// bypasses the file mode.
        /// </summary>
        /// <param name="path">The file to read. Not null.</param>
        /// <returns>True when the read succeeds.</returns>
        private static bool Reads(string path)
        {
            try
            {
                File.ReadAllText(path);
                return true;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("AdGrantsCliTests: the file mode stopped the read.", exception);
                return false;
            }
        }

        /// <summary>Copies the eight exports of the fixture account into a folder.</summary>
        /// <param name="folder">The folder to fill. Not null.</param>
        private static void CopyAccountTo(string folder)
        {
            string[] names =
            {
                "campaigns.csv",
                "ad-groups.csv",
                "ads.csv",
                "keywords.csv",
                "sitelinks.csv",
                "conversions.csv",
                "monthly.csv",
                "locations.csv",
            };
            for (int i = 0; i < names.Length; i++)
            {
                File.Copy(Path.Combine(AccountDirectory, names[i]), Path.Combine(folder, names[i]));
            }
        }

        /// <summary>Builds a temporary account folder that holds the given ad groups and ads in each.</summary>
        /// <param name="adGroups">The number of enabled ad groups of the campaign.</param>
        /// <param name="adsPerGroup">The number of enabled text ads in each ad group.</param>
        /// <returns>The folder. The caller deletes it.</returns>
        private static string WriteAccount(int adGroups, int adsPerGroup)
        {
            string folder = Path.Combine(Path.GetTempPath(), "adgrants-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);

            File.WriteAllText(
                Path.Combine(folder, "campaigns.csv"),
                "Campaign,Campaign status,Campaign type\nCommunity Outreach,Enabled,Search\n");

            StringBuilder groups = new StringBuilder("Campaign,Ad group,Ad group status\n");
            StringBuilder ads = new StringBuilder("Campaign,Ad group,Ad type,Ad status\n");
            for (int group = 1; group <= adGroups; group++)
            {
                groups.Append("Community Outreach,Group ").Append(group).Append(",Enabled\n");
                for (int ad = 1; ad <= adsPerGroup; ad++)
                {
                    ads.Append("Community Outreach,Group ").Append(group).Append(",Text ad,Enabled\n");
                }
            }

            File.WriteAllText(Path.Combine(folder, "ad-groups.csv"), groups.ToString());
            File.WriteAllText(Path.Combine(folder, "ads.csv"), ads.ToString());
            File.WriteAllText(
                Path.Combine(folder, "keywords.csv"),
                "Campaign,Ad group,Keyword,Match type,Keyword status,Quality Score,Impr.,Clicks\n"
                    + "Community Outreach,Group 1,mentoring for teens,Broad,Enabled,8,500,40\n");
            File.WriteAllText(
                Path.Combine(folder, "sitelinks.csv"),
                "Sitelink text,Final URL,Status,Campaign\n"
                    + "Donate now,https://example.org/donate,Enabled,Community Outreach\n"
                    + "Volunteer,https://example.org/volunteer,Enabled,Community Outreach\n");
            File.WriteAllText(
                Path.Combine(folder, "conversions.csv"),
                "Conversion action,Category,Type,Status,\"Include in \"\"Conversions\"\"\"\n"
                    + "Donation,Other,Webpage,Enabled,Yes\n");
            File.WriteAllText(
                Path.Combine(folder, "monthly.csv"),
                "Month,Impr.,Clicks,Conversions,Campaign\nNovember 2026,1000,120,3,Community Outreach\n");
            File.WriteAllText(
                Path.Combine(folder, "locations.csv"),
                "Campaign,Location,Targeting\nCommunity Outreach,Denver,Targeted\n");
            return folder;
        }

        /// <summary>Proves an account that follows every rule exits 0.</summary>
        [Fact]
        public void CleanFolder_Exit0()
        {
            string folder = WriteAccount(2, 2);
            try
            {
                int code = Run(new[] { folder }, out string output, out string error);

                Assert.Equal(0, code);
                Assert.Contains("Result: PASS", output, StringComparison.Ordinal);
                Assert.Equal(string.Empty, error);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>Proves the fixture account holds an error, so the gate exits 1 with the report.</summary>
        [Fact]
        public void ErrorFindings_Exit1()
        {
            int code = Run(new[] { AccountDirectory }, out string output, out string error);

            Assert.Equal(1, code);
            Assert.Contains("ERROR structure.ad-groups-per-campaign", output, StringComparison.Ordinal);
            Assert.Equal(string.Empty, error);
        }

        /// <summary>Proves a folder with warnings only passes the default gate, which fails on errors.</summary>
        [Fact]
        public void WarningOnly_FailOnError_Exit0()
        {
            string folder = WriteAccount(2, 1);
            try
            {
                int code = Run(new[] { folder }, out string output, out string error);

                Assert.Equal(0, code);
                Assert.Contains("WARNING structure.ads-per-ad-group", output, StringComparison.Ordinal);
                Assert.Contains("Result: PASS", output, StringComparison.Ordinal);
                Assert.Equal(string.Empty, error);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>Proves the same folder fails when the gate is set to warnings.</summary>
        [Fact]
        public void WarningOnly_FailOnWarning_Exit1()
        {
            string folder = WriteAccount(2, 1);
            try
            {
                int code = Run(new[] { folder, "--fail-on", "warning" }, out string output, out string error);

                Assert.Equal(1, code);
                Assert.Contains("WARNING structure.ads-per-ad-group", output, StringComparison.Ordinal);
                Assert.Equal(string.Empty, error);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>Proves an unknown option is invalid input: exit 2, the message and the usage, not a report.</summary>
        [Fact]
        public void UnknownFlag_Exit2()
        {
            int code = Run(new[] { "--verbose" }, out string output, out string error);

            Assert.Equal(2, code);
            Assert.Equal(string.Empty, output);
            Assert.Contains("--verbose", error, StringComparison.Ordinal);
            Assert.Contains("Usage:", error, StringComparison.Ordinal);
        }

        /// <summary>Proves a folder that does not exist is exit 2 with a message that names it.</summary>
        [Fact]
        public void MissingFolder_Exit2()
        {
            string missing = Path.Combine(Path.GetTempPath(), "adgrants-no-such-folder");

            int code = Run(new[] { missing }, out string output, out string error);

            Assert.Equal(2, code);
            Assert.Equal(string.Empty, output);
            Assert.Contains(missing, error, StringComparison.Ordinal);
            Assert.Contains("does not exist", error, StringComparison.Ordinal);
        }

        /// <summary>Proves an options file that is not JSON is exit 2 with one line that names the file.</summary>
        [Fact]
        public void BadOptionsJson_Exit2()
        {
            string path = Path.Combine(Path.GetTempPath(), "adgrants-options-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{ not json");
            try
            {
                int code = Run(new[] { AccountDirectory, "--options", path }, out string output, out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains(path, error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Proves an export the read cannot open, because its link target is gone, is exit 2 with one line and no stack
        /// trace, which is the IOException branch of the read.
        /// </summary>
        [Fact]
        public void BrokenExportLink_Exit2()
        {
            string folder = Path.Combine(Path.GetTempPath(), "adgrants-link-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                CopyAccountTo(folder);
                Directory.CreateDirectory(Path.Combine(folder, "gone"));
                File.CreateSymbolicLink(
                    Path.Combine(folder, "accounts.csv"),
                    Path.Combine(folder, "gone", "accounts.csv"));

                int code = Run(
                    new[] { folder, "--map", "Campaign=accounts.csv" },
                    out string output,
                    out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains("accounts.csv", error, StringComparison.Ordinal);
                Assert.Contains("could not be read", error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>
        /// Proves an export the account may not read is exit 2 with one line and no stack trace, which is the
        /// UnauthorizedAccessException branch of the read. A file mode is a Unix idea, so the test runs on Unix only, and
        /// it returns early when the process still reads the file, as a root account does.
        /// </summary>
        [Fact]
        public void DeniedExport_Exit2()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string folder = Path.Combine(Path.GetTempPath(), "adgrants-denied-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "accounts.csv");
            try
            {
                CopyAccountTo(folder);
                File.WriteAllText(path, "Campaign,Campaign status,Campaign type\nCommunity Outreach,Enabled,Search\n");
                File.SetUnixFileMode(path, UnixFileMode.None);
                if (Reads(path))
                {
                    return;
                }

                int code = Run(
                    new[] { folder, "--map", "Campaign=accounts.csv" },
                    out string output,
                    out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains("accounts.csv", error, StringComparison.Ordinal);
                Assert.Contains("could not be read", error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            }
            finally
            {
                if (!OperatingSystem.IsWindows() && File.Exists(path))
                {
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
                Directory.Delete(folder, true);
            }
        }

        /// <summary>Proves a baseline the tool cannot write is exit 2 with one line that names the file.</summary>
        [Fact]
        public void WriteBaselineToMissingFolder_Exit2()
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "adgrants-no-folder-" + Guid.NewGuid().ToString("N"),
                "known.json");

            int code = Run(new[] { AccountDirectory, "--write-baseline", path }, out string output, out string error);

            Assert.Equal(2, code);
            Assert.Equal(string.Empty, output);
            Assert.Contains(path, error, StringComparison.Ordinal);
            Assert.Contains("could not be written", error, StringComparison.Ordinal);
            Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
        }

        /// <summary>Proves a baseline without the fingerprints array is exit 2 with the reason, so a typo never hides a finding.</summary>
        [Fact]
        public void InvalidBaseline_Exit2()
        {
            string path = Path.Combine(Path.GetTempPath(), "adgrants-baseline-bad-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{ \"known\": [] }");
            try
            {
                int code = Run(new[] { AccountDirectory, "--baseline", path }, out string output, out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains("fingerprints array", error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>Proves a baseline that is not JSON is exit 2 with one line that names the file.</summary>
        [Fact]
        public void UnparseableBaseline_Exit2()
        {
            string path = Path.Combine(Path.GetTempPath(), "adgrants-baseline-json-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{ not json");
            try
            {
                int code = Run(new[] { AccountDirectory, "--baseline", path }, out string output, out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains(path, error, StringComparison.Ordinal);
                Assert.Contains("is not valid JSON", error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>Proves --map reads a report from another file name, so a renamed export still loads.</summary>
        [Fact]
        public void MapOverride_LoadsRenamedFile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "adgrants-map-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string[] names =
                {
                    "ad-groups.csv",
                    "ads.csv",
                    "keywords.csv",
                    "sitelinks.csv",
                    "conversions.csv",
                    "monthly.csv",
                    "locations.csv",
                };
                for (int i = 0; i < names.Length; i++)
                {
                    File.Copy(Path.Combine(AccountDirectory, names[i]), Path.Combine(folder, names[i]));
                }

                File.Copy(
                    Path.Combine(AccountDirectory, "campaigns.csv"),
                    Path.Combine(folder, "accounts.csv"));

                int code = Run(
                    new[] { folder, "--map", "Campaign=accounts.csv" },
                    out string output,
                    out string error);

                Assert.Equal(1, code);
                Assert.Contains("structure.ad-groups-per-campaign", output, StringComparison.Ordinal);
                Assert.Equal(string.Empty, error);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>Proves a written baseline suppresses every known finding on the next run, so it exits 0.</summary>
        [Fact]
        public void WriteBaselineThenBaseline_Exit0()
        {
            string path = Path.Combine(Path.GetTempPath(), "adgrants-baseline-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                int written = Run(new[] { AccountDirectory, "--write-baseline", path }, out string output, out string error);
                Assert.Equal(0, written);
                Assert.Contains("Wrote the baseline", output, StringComparison.Ordinal);
                Assert.Equal(string.Empty, error);

                int suppressed = Run(
                    new[] { AccountDirectory, "--baseline", path },
                    out string afterBaseline,
                    out string baselineError);

                Assert.Equal(0, suppressed);
                Assert.Contains("2 known finding(s) suppressed by the baseline.", afterBaseline, StringComparison.Ordinal);
                Assert.Contains("Result: PASS", afterBaseline, StringComparison.Ordinal);
                Assert.Equal(string.Empty, baselineError);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>Proves two runs give the same bytes, so a scheduled check compares cleanly.</summary>
        [Fact]
        public void Output_IsDeterministic()
        {
            int first = Run(new[] { AccountDirectory, "--format", "markdown" }, out string firstOutput, out string firstError);
            int second = Run(new[] { AccountDirectory, "--format", "markdown" }, out string secondOutput, out string secondError);

            Assert.Equal(2, first + second);
            Assert.Equal(firstOutput, secondOutput);
            Assert.Equal(firstError, secondError);
            Assert.DoesNotContain("\r", firstOutput, StringComparison.Ordinal);
        }

        /// <summary>Proves --help writes the usage and exits 0.</summary>
        [Fact]
        public void Help_ExitsZero()
        {
            int code = Run(new[] { "--help" }, out string output, out string error);

            Assert.Equal(0, code);
            Assert.Contains("--fail-on", output, StringComparison.Ordinal);
            Assert.Equal(string.Empty, error);
        }

        /// <summary>
        /// Proves a malformed export is exit 2 with one line that names the file and the line, never a stack trace, and the
        /// caught exception reaches the log with its type.
        /// </summary>
        [Fact]
        public void MalformedExport_Exit2WithOneLineAndALogLine()
        {
            string folder = Path.Combine(Path.GetTempPath(), "adgrants-malformed-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            List<LogMessage> logged = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Error && e.Log.Message != null
                    && e.Log.Message.StartsWith("adgrants-lint: ", StringComparison.Ordinal))
                {
                    lock (logged)
                    {
                        logged.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                string[] names =
                {
                    "campaigns.csv",
                    "ad-groups.csv",
                    "ads.csv",
                    "keywords.csv",
                    "sitelinks.csv",
                    "conversions.csv",
                    "locations.csv",
                };
                for (int i = 0; i < names.Length; i++)
                {
                    File.Copy(Path.Combine(AccountDirectory, names[i]), Path.Combine(folder, names[i]));
                }

                // A month of the wrong shape cannot be read, so the tool must name the line and the next step.
                File.WriteAllText(
                    Path.Combine(folder, "monthly.csv"),
                    "Month,Impr.,Clicks,Conversions\nJanuary,10,1,1\n");

                int code = Run(new[] { folder }, out string output, out string error);

                Assert.Equal(2, code);
                Assert.Equal(string.Empty, output);
                Assert.Contains("MonthlyAccountStats", error, StringComparison.Ordinal);
                Assert.Contains("row 2", error, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);

                LogMessage line = Assert.Single(logged);
                Assert.NotNull(line.Message);
                Assert.Contains("row 2", line.Message, StringComparison.Ordinal);
                Assert.NotNull(line.ExceptionType);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
                Directory.Delete(folder, true);
            }
        }
    }
}

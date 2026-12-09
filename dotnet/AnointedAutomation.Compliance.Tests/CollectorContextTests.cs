// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for <see cref="CollectorContext"/>: file lookup, path containment, path normalisation and bad input.
    /// </summary>
    public class CollectorContextTests : IDisposable
    {
        /// <summary>
        /// The warning the shared lookup logs when a directory that exists cannot be read.
        /// </summary>
        private const string DirectoryReadWarning = "CollectorContext.FileExists: the directory of '";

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

        /// <summary>
        /// A checkout holds a license file three folders deep, spelled with a capital letter, and the search asks for it
        /// in lower case. The file is found exactly once and reported as a path relative to the checkout using forward
        /// slashes only. Stored evidence has to read the same on every machine, otherwise a reviewer following a
        /// backslash path from a Windows scan finds nothing when the report is opened elsewhere.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A checkout that contains only a readme is searched for the usual license file names. The search returns an
        /// empty list instead of raising an error. A missing licence is a legitimate answer that becomes a finding, so a
        /// scan of an unlicensed repository must still finish and say so rather than collapse with an exception.
        /// </summary>
        [Fact]
        public void FindFiles_UnknownName_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "README.md"), "readme");

            CollectorContext context = new CollectorContext(Root);
            IReadOnlyList<string> matches = context.FindFiles("LICENSE", "LICENSE.md", "LICENSE.txt");

            Assert.Empty(matches);
        }

        /// <summary>
        /// License files are planted inside .git, node_modules, bin and obj, including one folder spelled with unusual
        /// capitalisation, and one more inside an ordinary docs folder. Only the docs copy is returned, so the excluded
        /// folders really are skipped. Searching generated and downloaded folders would make a large repository crawl and
        /// would credit the project with licences that belong to packages it merely installed.
        /// </summary>
        [Fact]
        public void FindFiles_SkippedDirectories_AreNotWalked()
        {
            string[] skipped = { ".git", "node_modules", "Node_Modules", "bin", "obj" };
            foreach (string name in skipped)
            {
                string directory = Path.Combine(Root, name, "nested");
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "LICENSE"), "MIT");
            }

            string kept = Path.Combine(Root, "docs");
            Directory.CreateDirectory(kept);
            File.WriteAllText(Path.Combine(kept, "LICENSE"), "MIT");

            CollectorContext context = new CollectorContext(Root);
            IReadOnlyList<string> matches = context.FindFiles("LICENSE");

            Assert.Single(matches);
            Assert.Equal("docs/LICENSE", matches[0]);
        }

        /// <summary>
        /// The search is called without being told any file names, although the checkout does contain a license. It
        /// answers with an empty list. A caller that forgets to supply the names it is looking for gets a harmless
        /// "nothing found" instead of a crash partway through an audit.
        /// </summary>
        [Fact]
        public void FindFiles_NoNames_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.Empty(context.FindFiles());
        }

        /// <summary>
        /// The search is given an empty name and a name made only of spaces while a real license file sits at the root.
        /// Both are ignored and nothing is returned. A blank entry in a configured list of names must not quietly latch
        /// onto the first file it meets, which would report the wrong document as the project's licence.
        /// </summary>
        [Fact]
        public void FindFiles_BlankName_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.Empty(context.FindFiles("", "   "));
        }

        /// <summary>
        /// The checkout path points at a folder that does not exist. Searching it returns an empty list instead of
        /// throwing. A mistyped path or a working copy that has been moved then produces a normal "nothing found"
        /// report, so the operator can see what happened rather than chasing a stack trace.
        /// </summary>
        [Fact]
        public void FindFiles_MissingRoot_ReturnsEmpty()
        {
            CollectorContext context = new CollectorContext(Path.Combine(Root, "no-such-checkout"));

            Assert.Empty(context.FindFiles("LICENSE"));
        }

        /// <summary>
        /// A context is created first with a root made only of spaces and then with no root supplied at all. Both
        /// attempts are refused and both name the offending input. Rejecting the bad value at construction means a later
        /// scan can never be launched from an accidental empty path and wander the whole file system while claiming to
        /// audit one repository.
        /// </summary>
        [Fact]
        public void Constructor_BlankRoot_Throws()
        {
            ArgumentException blank = Assert.Throws<ArgumentException>(() => new CollectorContext("   "));
            ArgumentException missing = Assert.Throws<ArgumentException>(() => new CollectorContext(NullArgument.Of<string>()));

            Assert.Equal("rootPath", blank.ParamName);
            Assert.Equal("rootPath", missing.ParamName);
        }

        /// <summary>
        /// A license file sits at the checkout root and is requested three ways: exactly as spelled on disk, with a
        /// leading "./", and in different capitalisation. All three report the file as present. That makes the answer the
        /// same on case-sensitive build servers and case-insensitive developer machines, so a repository cannot pass in
        /// one place and fail in the other.
        /// </summary>
        [Fact]
        public void FileExists_ExistingFile_ReturnsTrue()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE.md"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.True(context.FileExists("LICENSE.md"));
            Assert.True(context.FileExists("./LICENSE.md"));
            Assert.True(context.FileExists("license.MD"));
        }

        /// <summary>
        /// An empty checkout is asked for a license file it does not contain. The answer is a plain "not present". That
        /// answer feeds directly into a compliance finding, so it has to be a definite false rather than anything an
        /// operator would have to interpret.
        /// </summary>
        [Fact]
        public void FileExists_MissingFile_ReturnsFalse()
        {
            CollectorContext context = new CollectorContext(Root);

            Assert.False(context.FileExists("LICENSE"));
        }

        /// <summary>
        /// The lookup is given no path, an empty path and a path of only spaces. Each is answered "not present" without
        /// throwing. Malformed configuration can then never be mistaken for a file that exists, which would hand an
        /// auditor evidence that does not correspond to any real document.
        /// </summary>
        [Fact]
        public void FileExists_NullOrBlank_ReturnsFalse()
        {
            CollectorContext context = new CollectorContext(Root);

            Assert.False(context.FileExists(NullArgument.Of<string>()));
            Assert.False(context.FileExists(""));
            Assert.False(context.FileExists("   "));
        }

        /// <summary>
        /// A real file is written to the system temp folder, outside the checkout, and requested by its full absolute
        /// path. The lookup refuses it. Otherwise a scan could be talked into presenting a file from outside the
        /// repository it is auditing as proof of compliance, and that proof would be worthless because nobody reviewing
        /// the report would see the file.
        /// </summary>
        [Fact]
        public void FileExists_RootedAbsolutePath_ReturnsFalse()
        {
            string outside = Path.Combine(Path.GetTempPath(), "aa-compliance-outside-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "outside");
            try
            {
                CollectorContext context = new CollectorContext(Root);

                Assert.False(context.FileExists(outside));
            }
            finally
            {
                File.Delete(outside);
            }
        }

        /// <summary>
        /// A path containing a character the file system cannot accept is requested. The lookup reports the file as
        /// absent and records a warning saying the path is not valid. An operator who mistyped a required evidence name
        /// needs that clue: silently swallowing the problem would look exactly like a repository that is missing the
        /// document.
        /// </summary>
        [Fact]
        public void FileExists_PathWithNullCharacter_ReturnsFalseAndLogsWarning()
        {
            CollectorContext context = new CollectorContext(Root);
            bool warned = false;
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("CollectorContext.FileExists: the path 'LICENSE\u0000x' is not valid.", StringComparison.Ordinal))
                {
                    warned = true;
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                Assert.False(context.FileExists("LICENSE\u0000x"));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.True(warned, "an invalid path must be logged as a warning, not swallowed");
        }

        /// <summary>
        /// A file is requested inside a folder that has never existed. That is an ordinary "not there", not a failure to
        /// read anything: the lookup returns false, leaves the reported path empty and raises no directory-read warning,
        /// and the folder is confirmed absent. Warning only when a folder genuinely cannot be read keeps those warnings
        /// worth reading, instead of training operators to ignore one that fires on every missing path.
        /// </summary>
        [Fact]
        public void FileExists_ParentDirectoryMissing_ReturnsFalseWithoutWarning()
        {
            CollectorContext context = new CollectorContext(Root);
            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning && e.Log.Message != null
                    && e.Log.Message.StartsWith(DirectoryReadWarning, StringComparison.Ordinal))
                {
                    lock (warnings)
                    {
                        warnings.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            string actual;
            bool found;
            bool exists;
            try
            {
                exists = context.FileExists("docs/LICENSE");
                found = context.TryFindFile("docs/LICENSE", out actual);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.False(exists);
            Assert.False(found);
            Assert.Equal(string.Empty, actual);
            Assert.False(Directory.Exists(Path.Combine(Root, "docs")));
            Assert.Empty(warnings);
        }

        /// <summary>
        /// The directory listing fails with an IO error while the folder itself exists. The lookup reports the file as
        /// absent, leaves the path empty and logs exactly one warning saying the directory could not be read. The failure
        /// arrives through the enumeration seam rather than through file permissions, so the same catch is exercised
        /// whether the suite runs as root in a container, as an ordinary user or on Windows. Logging exactly once
        /// matters: an unreadable folder should tell the operator once, not bury the report in repeated copies of the
        /// same warning.
        /// </summary>
        [Fact]
        public void TryMatchFileName_EnumerationThrowsIOException_ReturnsFalseAndLogsOneWarning()
        {
            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning && e.Log.Message != null
                    && e.Log.Message.StartsWith(DirectoryReadWarning, StringComparison.Ordinal))
                {
                    lock (warnings)
                    {
                        warnings.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            string actual;
            bool matched;
            try
            {
                matched = CollectorContext.TryMatchFileName(
                    Path.Combine(Root, "LICENSE"),
                    out actual,
                    _ => throw new IOException("The directory could not be listed."));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.False(matched);
            Assert.Equal(string.Empty, actual);
            Assert.Single(warnings);
            Assert.StartsWith(DirectoryReadWarning, warnings[0].Message, StringComparison.Ordinal);
            Assert.Contains(Path.Combine(Root, "LICENSE"), warnings[0].Message);
        }

        /// <summary>
        /// The directory listing is denied rather than broken. The lookup again reports the file as absent, leaves the
        /// path empty and logs exactly one directory-read warning with the same message the IO case uses. Denied access
        /// is the failure a locked down checkout actually produces, and injecting it keeps that answer testable without
        /// an account that can be trusted to lack permission.
        /// </summary>
        [Fact]
        public void TryMatchFileName_EnumerationThrowsUnauthorizedAccess_ReturnsFalseAndLogsOneWarning()
        {
            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning && e.Log.Message != null
                    && e.Log.Message.StartsWith(DirectoryReadWarning, StringComparison.Ordinal))
                {
                    lock (warnings)
                    {
                        warnings.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            string actual;
            bool matched;
            try
            {
                matched = CollectorContext.TryMatchFileName(
                    Path.Combine(Root, "LICENSE"),
                    out actual,
                    _ => throw new UnauthorizedAccessException("The directory is not readable."));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.False(matched);
            Assert.Equal(string.Empty, actual);
            Assert.Single(warnings);
            Assert.StartsWith(DirectoryReadWarning, warnings[0].Message, StringComparison.Ordinal);
            Assert.Contains(Path.Combine(Root, "LICENSE"), warnings[0].Message);
        }

        /// <summary>
        /// The listing holds the file twice, once in lower case and once exactly as asked for, with the lower case entry
        /// first. The lookup returns the exact spelling, not the first entry that merely ignores case. Evidence then
        /// names the file a reader will find, and the order of a directory listing cannot change which path a report
        /// points at.
        /// </summary>
        [Fact]
        public void TryMatchFileName_ExactNameAfterIgnoreCaseMatch_ReturnsExactPath()
        {
            string ignoreCaseCandidate = Path.Combine(Root, "license");
            string exactCandidate = Path.Combine(Root, "LICENSE");
            List<string> listing = new List<string> { ignoreCaseCandidate, exactCandidate };

            string actual;
            bool matched = CollectorContext.TryMatchFileName(
                Path.Combine(Root, "LICENSE"),
                out actual,
                _ => listing);

            Assert.True(matched);
            Assert.Equal(exactCandidate, actual);
        }

        /// <summary>
        /// A license file is requested by its path relative to the checkout and does exist there. The lookup succeeds and
        /// hands back that same relative path. Evidence has to be stored in this relative form so a report can be shared
        /// with a customer or auditor without exposing the folder layout of the machine that ran the scan.
        /// </summary>
        [Fact]
        public void TryFindFile_ExistingFile_ReturnsRelativePath()
        {
            string nested = Path.Combine(Root, "docs");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "LICENSE.md"), "MIT");

            CollectorContext context = new CollectorContext(Root);
            string actual;

            Assert.True(context.TryFindFile("docs/LICENSE.md", out actual));
            Assert.Equal("docs/LICENSE.md", actual);
        }

        /// <summary>
        /// The file on disk is called "license" while the lookup asks for "LICENSE". The lookup succeeds and returns the
        /// spelling that is actually on disk. Evidence should therefore name a file that a reader opening the repository
        /// will find, and two machines that differ only in how they capitalise a file produce the same trustworthy report.
        /// </summary>
        [Fact]
        public void TryFindFile_DifferentCase_ReturnsOnDiskName()
        {
            File.WriteAllText(Path.Combine(Root, "license"), "MIT");

            CollectorContext context = new CollectorContext(Root);
            string actual;

            Assert.True(context.TryFindFile("LICENSE", out actual));
            Assert.Equal("license", actual);
        }

        /// <summary>
        /// Four unusable paths are tried in turn: none at all, spaces only, a ".." climb to a real file in the temp
        /// folder, and that file's absolute path. Each is refused and each leaves the reported path empty. Emptying the
        /// output on refusal stops an earlier successful lookup from being reused, so a control cannot end up attaching
        /// the wrong document as its evidence.
        /// </summary>
        [Fact]
        public void TryFindFile_BlankOrOutsideRoot_ReturnsFalseWithEmptyPath()
        {
            string outside = Path.Combine(Path.GetTempPath(), "aa-compliance-outside-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "outside");
            try
            {
                CollectorContext context = new CollectorContext(Root);
                string actual;

                Assert.False(context.TryFindFile(NullArgument.Of<string>(), out actual));
                Assert.Equal(string.Empty, actual);
                Assert.False(context.TryFindFile("   ", out actual));
                Assert.Equal(string.Empty, actual);
                Assert.False(context.TryFindFile("../" + Path.GetFileName(outside), out actual));
                Assert.Equal(string.Empty, actual);
                Assert.False(context.TryFindFile(outside, out actual));
                Assert.Equal(string.Empty, actual);
            }
            finally
            {
                File.Delete(outside);
            }
        }

        /// <summary>
        /// A ".." path aimed at a real file just outside the checkout is requested. The lookup refuses it. Directory
        /// traversal must never reach outside the audited repository, or a crafted evidence name could make a scan report
        /// on files the reviewer will never see and cannot verify.
        /// </summary>
        [Fact]
        public void FileExists_ParentEscape_ReturnsFalse()
        {
            string outside = Path.Combine(Path.GetTempPath(), "aa-compliance-outside-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "outside");
            try
            {
                CollectorContext context = new CollectorContext(Root);

                Assert.False(context.FileExists("../" + Path.GetFileName(outside)));
            }
            finally
            {
                File.Delete(outside);
            }
        }

        /// <summary>
        /// A checkout root is supplied first with a trailing slash and then written with backslashes and a trailing
        /// slash. Both report one canonical root path with forward slashes and no backslashes left in it. Every stored
        /// file path is built from this root, so a stray slash or backslash would break comparisons and produce evidence
        /// paths that point nowhere.
        /// </summary>
        [Fact]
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

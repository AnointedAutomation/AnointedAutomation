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
        private const string DirectoryReadWarning = "CollectorContext.FileExists: the directory could not be read.";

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
        /// Verifies that the walk never descends into .git, node_modules, bin or obj, whatever the segment's case.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that calling the lookup without names returns an empty list.
        /// </summary>
        public void FindFiles_NoNames_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.Empty(context.FindFiles());
        }

        [Fact]
        /// <summary>
        /// Verifies that a blank name is ignored and not treated as a file to find.
        /// </summary>
        public void FindFiles_BlankName_ReturnsEmpty()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.Empty(context.FindFiles("", "   "));
        }

        [Fact]
        /// <summary>
        /// Verifies that a root that does not exist returns an empty list instead of throwing.
        /// </summary>
        public void FindFiles_MissingRoot_ReturnsEmpty()
        {
            CollectorContext context = new CollectorContext(Path.Combine(Root, "no-such-checkout"));

            Assert.Empty(context.FindFiles("LICENSE"));
        }

        [Fact]
        /// <summary>
        /// Verifies that a blank root is refused.
        /// </summary>
        public void Constructor_BlankRoot_Throws()
        {
            ArgumentException blank = Assert.Throws<ArgumentException>(() => new CollectorContext("   "));
            ArgumentException missing = Assert.Throws<ArgumentException>(() => new CollectorContext(null!));

            Assert.Equal("rootPath", blank.ParamName);
            Assert.Equal("rootPath", missing.ParamName);
        }

        [Fact]
        /// <summary>
        /// Verifies that a file at the root is found, whatever the case of the requested name.
        /// </summary>
        public void FileExists_ExistingFile_ReturnsTrue()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE.md"), "MIT");

            CollectorContext context = new CollectorContext(Root);

            Assert.True(context.FileExists("LICENSE.md"));
            Assert.True(context.FileExists("./LICENSE.md"));
            Assert.True(context.FileExists("license.MD"));
        }

        [Fact]
        /// <summary>
        /// Verifies that a file that is not there returns false.
        /// </summary>
        public void FileExists_MissingFile_ReturnsFalse()
        {
            CollectorContext context = new CollectorContext(Root);

            Assert.False(context.FileExists("LICENSE"));
        }

        [Fact]
        /// <summary>
        /// Verifies that a null or blank path returns false.
        /// </summary>
        public void FileExists_NullOrBlank_ReturnsFalse()
        {
            CollectorContext context = new CollectorContext(Root);

            Assert.False(context.FileExists(null!));
            Assert.False(context.FileExists(""));
            Assert.False(context.FileExists("   "));
        }

        [Fact]
        /// <summary>
        /// Verifies that an absolute path to an existing file outside the root returns false.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that an invalid path is reported as missing instead of throwing, and that the refusal is logged.
        /// </summary>
        public void FileExists_PathWithNullCharacter_ReturnsFalseAndLogsWarning()
        {
            CollectorContext context = new CollectorContext(Root);
            bool warned = false;
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("CollectorContext.FileExists: the path is not valid.", StringComparison.Ordinal))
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

        [Fact]
        /// <summary>
        /// Verifies that a path whose parent folder does not exist is an ordinary miss: false, an empty actual path
        /// and no directory-read warning, because nothing went wrong.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a directory that exists but cannot be read is a real read failure: the lookup returns false and
        /// logs the directory-read warning exactly once. Unix file modes drive the catch; Windows cannot deny the owner
        /// through them, so there the catch is left to the Unix lane.
        /// </summary>
        public void FileExists_DirectoryThatCannotBeRead_ReturnsFalseAndLogsOneWarning()
        {
            // A privileged process (root, or an elevated administrator) bypasses Unix permission bits, so denying the
            // folder would leave the catch untouched and the warning list empty. Fail loudly rather than pass a vacuous
            // assertion: the suite is meant to run unprivileged, as continuous integration does.
            if (!OperatingSystem.IsWindows())
            {
                Assert.False(
                    Environment.IsPrivilegedProcess,
                    "Run the test suite as a non-privileged user; root bypasses the permission check this test needs.");
            }

            string locked = Path.Combine(Root, "locked");
            Directory.CreateDirectory(locked);
            File.WriteAllText(Path.Combine(Root, "README.md"), "readme");

            if (OperatingSystem.IsWindows())
            {
                CollectorContext windowsContext = new CollectorContext(Root);

                Assert.False(windowsContext.FileExists("locked/LICENSE"));
                return;
            }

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
            try
            {
                File.SetUnixFileMode(locked, UnixFileMode.None);
                try
                {
                    CollectorContext context = new CollectorContext(Root);
                    string actual;

                    Assert.False(context.TryFindFile("locked/LICENSE", out actual));
                    Assert.Equal(string.Empty, actual);
                    Assert.Single(warnings);
                }
                finally
                {
                    File.SetUnixFileMode(
                        locked,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        [Fact]
        /// <summary>
        /// Verifies that the shared lookup returns the repository relative path of a file that is on disk.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a case-insensitive hit reports the file name as it is on disk, not the requested name.
        /// </summary>
        public void TryFindFile_DifferentCase_ReturnsOnDiskName()
        {
            File.WriteAllText(Path.Combine(Root, "license"), "MIT");

            CollectorContext context = new CollectorContext(Root);
            string actual;

            Assert.True(context.TryFindFile("LICENSE", out actual));
            Assert.Equal("license", actual);
        }

        [Fact]
        /// <summary>
        /// Verifies that a blank or escaping path is refused and leaves the actual path empty.
        /// </summary>
        public void TryFindFile_BlankOrOutsideRoot_ReturnsFalseWithEmptyPath()
        {
            string outside = Path.Combine(Path.GetTempPath(), "aa-compliance-outside-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "outside");
            try
            {
                CollectorContext context = new CollectorContext(Root);
                string actual;

                Assert.False(context.TryFindFile(null!, out actual));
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

        [Fact]
        /// <summary>
        /// Verifies that a parent traversal to an existing file outside the root returns false.
        /// </summary>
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

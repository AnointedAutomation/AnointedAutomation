// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the diff-set computation: only changed .cs files are kept, backslashes become forward slashes,
    /// duplicates collapse and the result is sorted.
    /// </summary>
    public class DiffSetTests
    {
        /// <summary>
        /// Proves the changed .cs files are kept, other files are dropped and paths are normalized.
        /// </summary>
        [Fact]
        public void Compute_KeepsOnlyChangedCSharpFiles()
        {
            string[] output = { "src/Foo.cs", "src/Bar.cs", "src/Baz.txt", "src\\Qux.cs", "src/Bar.cs", string.Empty };
            string gitOutput = string.Join("\n", output);

            IReadOnlyList<string> files = DiffSet.Compute("base", _ => gitOutput);

            Assert.Equal(3, files.Count);
            Assert.Equal("src/Bar.cs", files[0]);
            Assert.Equal("src/Foo.cs", files[1]);
            Assert.Equal("src/Qux.cs", files[2]);
        }

        /// <summary>
        /// Proves a null base ref fails with a clear error instead of a sweep of the whole repository.
        /// </summary>
        [Fact]
        public void Compute_NullBaseRef_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DiffSet.Compute(null!, _ => string.Empty));
        }

        /// <summary>
        /// Proves a null git command fails with a clear error instead of a sweep of the whole repository.
        /// </summary>
        [Fact]
        public void Compute_NullGit_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DiffSet.Compute("base", null!));
        }

        /// <summary>
        /// Proves git is asked for the merge-base diff of the base ref, so the diff set is scoped to the change.
        /// </summary>
        [Fact]
        public void Compute_UsesTheBaseRef()
        {
            List<string[]> calls = new List<string[]>();
            string GitCommand(string[] args)
            {
                calls.Add(args);
                return string.Empty;
            }

            _ = DiffSet.Compute("origin/develop", GitCommand);
            Assert.Contains(calls, args => args.Contains("origin/develop...HEAD"));
        }
    }
}
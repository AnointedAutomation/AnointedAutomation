// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Optimization;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.Optimization.Tests
{

    public class FileComparatorTests
    {

        [Fact]
        public void CompareFiles_MissingFile_Throws()
        {
            Assert.Throws<FileNotFoundException>(() =>
                FileComparator.CompareFiles(
                    Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
                    Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));
        }
        [Fact]
        public void CompareFiles_TrueWhenDiffer_FalseWhenSame()
        {
            string a = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string b = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                File.WriteAllText(a, "same");
                File.WriteAllText(b, "same");
                Assert.False(FileComparator.CompareFiles(a, b));

                File.WriteAllText(b, "different");
                Assert.True(FileComparator.CompareFiles(a, b));
            }
            finally
            {
                File.Delete(a);
                File.Delete(b);
            }
        }

        [Fact]
        public void ReplaceFile_OverwritesTarget()
        {
            string a = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string b = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                File.WriteAllText(a, "old");
                File.WriteAllText(b, "new");
                FileComparator.ReplaceFile(a, b);
                Assert.Equal("new", File.ReadAllText(a));
            }
            finally
            {
                File.Delete(a);
                File.Delete(b);
            }
        }
    }
}

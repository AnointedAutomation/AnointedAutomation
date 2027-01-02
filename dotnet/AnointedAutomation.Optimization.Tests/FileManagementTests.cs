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

    public class FileManagementTests
    {
        [Fact]
        public void CreateAndDelete_Directory_AndFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            FileManagement.CreateDirectory(dir);
            Assert.True(Directory.Exists(dir));

            string file = Path.Combine(dir, "a.txt");
            FileManagement.CreateFile(file);
            Assert.True(File.Exists(file));

            FileManagement.DeleteFile(file);
            Assert.False(File.Exists(file));

            FileManagement.DeleteDirectory(dir, true);
            Assert.False(Directory.Exists(dir));
        }

        [Fact]
        public void DeleteTry_ReturnsNullOnSuccess_AndNoThrowOnMissing()
        {
            Assert.Null(FileManagement.DeleteFileTry(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));
            Assert.Null(FileManagement.DeleteDirectoryTry(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), true));
        }

        [Fact]
        public void LineChanger_ResizesWhenBeyondLength()
        {
            string[] arr = { "one", "two" };
            string[] result = FileManagement.LineChanger(arr, "five", 4);
            Assert.Equal(5, result.Length);
            Assert.Equal("five", result[4]);
        }
    }
}

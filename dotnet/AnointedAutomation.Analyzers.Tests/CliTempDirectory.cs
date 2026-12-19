// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// A temporary directory for the analyzer CLI tests, removed when the test finishes.
    /// </summary>
    internal sealed class CliTempDirectory : IDisposable
    {
        /// <summary>
        /// Creates the temporary directory.
        /// </summary>
        public CliTempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anointed-analyze-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        /// <summary>
        /// The full path of the directory.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Writes a file in this directory, creating parent directories when the name has separators.
        /// </summary>
        /// <param name="name">The relative file name.</param>
        /// <param name="contents">The file text.</param>
        /// <returns>The full path of the file.</returns>
        public string WriteFile(string name, string contents)
        {
            string fullPath = System.IO.Path.Combine(Path, name);
            string? directory = System.IO.Path.GetDirectoryName(fullPath);
            if (directory != null)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, contents);
            return fullPath;
        }

        /// <summary>
        /// Deletes the directory and everything in it.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}

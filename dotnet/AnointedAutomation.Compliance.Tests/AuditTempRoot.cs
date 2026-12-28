// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    internal sealed class AuditTempRoot : IDisposable
    {
        /// <summary>
        /// Creates the root.
        /// </summary>
        public AuditTempRoot()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-compliance-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        /// <summary>
        /// The root path.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Removes the root.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }

        /// <summary>
        /// Writes a file under the root, creating its directory.
        /// </summary>
        /// <param name="relativePath">The file path relative to the root.</param>
        /// <param name="text">The contents.</param>
        public void Write(string relativePath, string text)
        {
            string path = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }
}

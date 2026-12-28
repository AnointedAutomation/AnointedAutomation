// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Utility.CommandLine
{
    /// <summary>Writes the text files the command-line tools produce, creating the parent directory.</summary>
    internal static class OutputFile
    {
        /// <summary>Writes text to a file, creating its directory when the path has one.</summary>
        /// <param name="path">The file to write.</param>
        /// <param name="text">The contents.</param>
        internal static void Write(string path, string text)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, text);
        }
    }
}

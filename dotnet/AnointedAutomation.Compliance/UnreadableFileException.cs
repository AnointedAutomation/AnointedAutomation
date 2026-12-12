// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Thrown when a scan admitted a file whose text then could not be read. The checkout records the file in
    /// <see cref="ScanScope.UnreadableFiles"/>, and the collector that needed it fails instead of scanning empty text.
    /// </summary>
    public sealed class UnreadableFileException : Exception
    {
        /// <summary>
        /// Creates the exception for one file.
        /// </summary>
        /// <param name="relativePath">The repository relative path of the file.</param>
        public UnreadableFileException(string relativePath)
            : base("The file '" + relativePath + "' was admitted to the scan but could not be read, so it was not scanned.")
        {
            RelativePath = relativePath;
        }

        /// <summary>
        /// The repository relative path of the file.
        /// </summary>
        public string RelativePath { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ScanFileNames;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// One kind of personal data detected in the source, with the first place it was found.
    /// </summary>
    internal sealed class DetectedField
    {
        /// <summary>
        /// Creates a detected field.
        /// </summary>
        /// <param name="name">The canonical field name.</param>
        /// <param name="filePath">The file it was first found in.</param>
        /// <param name="line">The one based line it was first found on.</param>
        public DetectedField(string name, string filePath, int line)
        {
            Name = name;
            FilePath = filePath;
            this.line = line;
        }

        /// <summary>
        /// The repository relative path of the file it was first found in.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FilePath { get; }

        /// <summary>
        /// The one based line it was first found on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int line { get; }

        /// <summary>
        /// The canonical field name, for example <c>email</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
    }
}

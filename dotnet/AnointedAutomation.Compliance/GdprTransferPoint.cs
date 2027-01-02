// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// One third-party processor endpoint the code calls, with where it was first found.
    /// </summary>
    internal sealed class GdprTransferPoint
    {
        /// <summary>
        /// Creates a transfer point.
        /// </summary>
        /// <param name="host">The processor host.</param>
        /// <param name="filePath">The file it was first found in.</param>
        /// <param name="line">The one based line it was first found on.</param>
        public GdprTransferPoint(string host, string filePath, int line)
        {
            Host = host;
            FilePath = filePath;
            this.line = line;
        }

        /// <summary>
        /// The repository relative path of the file it was first found in.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FilePath { get; }

        /// <summary>
        /// The processor host, for example <c>api.sendgrid.com</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Host { get; }

        /// <summary>
        /// The one based line it was first found on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int line { get; }
    }
}

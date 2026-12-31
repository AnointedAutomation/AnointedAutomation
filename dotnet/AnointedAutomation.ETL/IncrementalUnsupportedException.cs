// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when the source cannot support safe incremental extraction.</summary>
    public sealed class IncrementalUnsupportedException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="report">Support report with the reasons.</param>
        public IncrementalUnsupportedException(IncrementalSupportReport report) : base(BuildMessage(report))
        {
            Report = report ?? throw new ArgumentNullException(nameof(report));
        }

        /// <summary>Gets the support report.</summary>
        public IncrementalSupportReport Report { get; }

        private static string BuildMessage(IncrementalSupportReport report)
        {
            return "Incremental extraction is unsupported: " + string.Join("; ", report.Reasons);
        }
    }

}

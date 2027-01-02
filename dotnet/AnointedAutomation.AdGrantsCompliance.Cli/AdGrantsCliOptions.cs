// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.AdGrantsCompliance.Import;
using AnointedAutomation.AdGrantsCompliance.Reporting;
using AnointedAutomation.Logging;

using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>The parsed command line of the tool.</summary>
    internal sealed class AdGrantsCliOptions
    {
        /// <summary>The baseline file to read, or null.</summary>
        internal string? BaselinePath { get; set; }

        /// <summary>The least severity that fails the gate: error or warning.</summary>
        internal string FailOn { get; set; } = "error";

        /// <summary>The folder with the CSV exports.</summary>
        internal string? Folder { get; set; }

        /// <summary>The report format: text, markdown, json or sarif.</summary>
        internal string Format { get; set; } = "text";

        /// <summary>True when the usage text was asked for.</summary>
        internal bool Help { get; set; }

        /// <summary>The report type to file name overrides, in the order they were given.</summary>
        internal Dictionary<ReportType, string> Map { get; } = new Dictionary<ReportType, string>();

        /// <summary>The JSON options file to read, or null.</summary>
        internal string? OptionsPath { get; set; }

        /// <summary>The baseline file to write, or null.</summary>
        internal string? WriteBaselinePath { get; set; }
    }
}

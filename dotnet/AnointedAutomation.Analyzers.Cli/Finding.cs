// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// One analyzer finding, in the shape the summary, the JSON file, the SARIF file and the baseline share.
    /// </summary>
    internal sealed class Finding
    {

        /// <summary>
        /// Gets or sets the column the finding starts on, or 0 when it has no location.
        /// </summary>
        public int column { get; set; }

        /// <summary>
        /// Gets or sets the line the finding starts on, or 0 when it has no location.
        /// </summary>
        public int line { get; set; }

        /// <summary>
        /// Gets or sets the diagnostic message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the repo-relative path of the file, with forward slashes, or an empty string when the finding
        /// has no source location (a malformed .editorconfig option).
        /// </summary>
        public string Path { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the diagnostic id, for example <c>AA0007</c>.
        /// </summary>
        public string RuleId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the effective severity, so an .editorconfig <c>dotnet_diagnostic.AA0007.severity</c> is honored.
        /// </summary>
        public DiagnosticSeverity severity { get; set; }

        /// <summary>
        /// Gets the severity as the lower-case word the JSON file and the SARIF level use.
        /// </summary>
        public string SeverityText => severity == DiagnosticSeverity.Error ? "error" : "warning";

    }
}

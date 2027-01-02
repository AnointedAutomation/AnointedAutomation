// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The descriptors that belong to the shared infrastructure rather than to a rule.
    /// </summary>
    internal static class AnalyzerDiagnostics
    {
        /// <summary>
        /// Reports a configured analyzer option whose value cannot be read. The rule keeps its declared default, so a
        /// typo never silently changes behaviour; the error names the key and the value.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidOption = new DiagnosticDescriptor(
            id: DiagnosticIds.InvalidOption,
            title: "Invalid analyzer option",
            messageFormat: "Invalid analyzer option {0}: {1}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An Anointed Automation analyzer option is set to a value it cannot read. The setting is not ignored: the rule uses its declared default and reports this error with the key and the value.");

    }
}

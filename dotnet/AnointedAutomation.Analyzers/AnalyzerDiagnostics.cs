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

        /// <summary>
        /// AA0032: file name must match type name.
        /// </summary>
        internal static readonly DiagnosticDescriptor FileNameMatchesType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule30,
            title: "File name must match type name",
            messageFormat: "The file name must match the type name '{0}'",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The file name must match the type name of the declared type.",
            helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0032.md");

        /// <summary>
        /// AA0033: use System.Threading.Lock instead of object.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseLockType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule31,
            title: "Use System.Threading.Lock instead of object",
            messageFormat: "Use System.Threading.Lock instead of {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Prefer System.Threading.Lock over object for thread synchronization.",
            helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0033.md");

        /// <summary>
        /// AA0034: unnecessary async/await.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnnecessaryAsync = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule32,
            title: "Unnecessary async/await",
            messageFormat: "Consider making this method synchronous: {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The method can be made synchronous without changing behaviour.",
            helpLinkUri: "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0034.md");
    }
}

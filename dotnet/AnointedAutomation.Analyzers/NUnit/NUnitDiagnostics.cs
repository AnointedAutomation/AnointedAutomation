// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// The descriptors for the NUnit structure rules ported from NUnit.Analyzers 4.16.0 as AA0101 to AA0120.
    /// </summary>
    internal static class NUnitDiagnostics
    {
        private static readonly string HelpLinkPrefix = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/";

        private const string Category = "AnointedAutomation.NUnit";

        /// <summary>AA0101: The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method.</summary>
        internal static readonly DiagnosticDescriptor TestCaseParameterTypeMismatch = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule101,
            title: "The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method",
            messageFormat: "The value of the argument at position '{0}' of type {1} cannot be assigned to the parameter '{2}' of type {3}",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method.",
            helpLinkUri: HelpLinkPrefix + "AA0101.md");

        /// <summary>AA0102: The TestCaseSource should use nameof operator to specify target.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceStringUsage = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule102,
            title: "The TestCaseSource should use nameof operator to specify target",
            messageFormat: "Consider using nameof({0}) instead of \"{1}\"",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The TestCaseSource should use nameof operator to specify target.",
            helpLinkUri: HelpLinkPrefix + "AA0102.md");

        /// <summary>AA0103: The TestCaseAttribute provided too few arguments.</summary>
        internal static readonly DiagnosticDescriptor TestCaseNotEnoughArguments = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule103,
            title: "The TestCaseAttribute provided too few arguments",
            messageFormat: "The TestCaseAttribute provided too few arguments. Expected '{0}', but got '{1}'.",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The number of arguments provided by a TestCaseAttribute must match the number of parameters of the method.",
            helpLinkUri: HelpLinkPrefix + "AA0103.md");

        /// <summary>AA0104: The TestCaseAttribute provided too many arguments.</summary>
        internal static readonly DiagnosticDescriptor TestCaseTooManyArguments = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule104,
            title: "The TestCaseAttribute provided too many arguments",
            messageFormat: "The TestCaseAttribute provided too many arguments. Expected '{0}', but got '{1}'.",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The number of arguments provided by a TestCaseAttribute must match the number of parameters of the method.",
            helpLinkUri: HelpLinkPrefix + "AA0104.md");

        /// <summary>AA0105: The type of the value specified via ExpectedResult must match the return type of the method.</summary>
        internal static readonly DiagnosticDescriptor TestMethodExpectedResultTypeMismatch = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule105,
            title: "The type of the value specified via ExpectedResult must match the return type of the method",
            messageFormat: "The type of the value specified via ExpectedResult cannot match the method's return type '{0}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The type of the value specified via ExpectedResult must match the return type of the method. Otherwise, this will lead to an error at run-time.",
            helpLinkUri: HelpLinkPrefix + "AA0105.md");

        /// <summary>AA0106: ExpectedResult must not be specified when the method returns void.</summary>
        internal static readonly DiagnosticDescriptor TestMethodSpecifiedExpectedResultForVoid = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule106,
            title: "ExpectedResult must not be specified when the method returns void",
            messageFormat: "Don't specify ExpectedResult when the method returns void",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "ExpectedResult must not be specified when the method returns void. This will lead to an error at run-time.",
            helpLinkUri: HelpLinkPrefix + "AA0106.md");

        /// <summary>AA0107: The method has non-void return type, but no result is expected in ExpectedResult.</summary>
        internal static readonly DiagnosticDescriptor TestMethodNoExpectedResultButNonVoidReturnType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule107,
            title: "The method has non-void return type, but no result is expected in ExpectedResult",
            messageFormat: "The method has non-void return type '{0}', but no result is expected in ExpectedResult",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The method has non-void return type, but no result is expected in ExpectedResult.",
            helpLinkUri: HelpLinkPrefix + "AA0107.md");

        /// <summary>AA0108: Specifying ParallelScope.Self on assembly level has no effect.</summary>
        internal static readonly DiagnosticDescriptor ParallelScopeSelfNoEffectOnAssembly = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule108,
            title: "Specifying ParallelScope.Self on assembly level has no effect",
            messageFormat: "Specifying ParallelScope.Self on assembly level has no effect",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "Specifying ParallelScope.Self on assembly level has no effect.",
            helpLinkUri: HelpLinkPrefix + "AA0108.md",
            customTags: WellKnownDiagnosticTags.CompilationEnd });

        /// <summary>AA0109: One may not specify ParallelScope.Children on a non-parameterized test method.</summary>
        internal static readonly DiagnosticDescriptor ParallelScopeChildrenOnNonParameterizedTestMethod = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule109,
            title: "One may not specify ParallelScope.Children on a non-parameterized test method",
            messageFormat: "One may not specify ParallelScope.Children on a non-parameterized test method",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "One may not specify ParallelScope.Children on a non-parameterized test method.",
            helpLinkUri: HelpLinkPrefix + "AA0109.md");

        /// <summary>AA0110: One may not specify ParallelScope.Fixtures on a test method.</summary>
        internal static readonly DiagnosticDescriptor ParallelScopeFixturesOnTestMethod = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule110,
            title: "One may not specify ParallelScope.Fixtures on a test method",
            messageFormat: "One may not specify ParallelScope.Fixtures on a test method",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "One may not specify ParallelScope.Fixtures on a test method.",
            helpLinkUri: HelpLinkPrefix + "AA0110.md");

        /// <summary>AA0111: The TestCaseSource argument does not specify an existing member.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceIsMissing = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule111,
            title: "The TestCaseSource argument does not specify an existing member",
            messageFormat: "The TestCaseSource argument '{0}' does not specify an existing member",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The TestCaseSource argument does not specify an existing member. This will lead to an error at run-time.",
            helpLinkUri: HelpLinkPrefix + "AA0111.md");

        /// <summary>AA0112: The async test method must have a non-void return type.</summary>
        internal static readonly DiagnosticDescriptor TestMethodAsyncNoExpectedResultAndVoidReturnType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule112,
            title: "The async test method must have a non-void return type",
            messageFormat: "The async test method must have a non-void return type",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The async test method must have a non-void return type.",
            helpLinkUri: HelpLinkPrefix + "AA0112.md");

        /// <summary>AA0113: The async test method must have a non-generic Task return type when no result is expected.</summary>
        internal static readonly DiagnosticDescriptor TestMethodAsyncNoExpectedResultAndNonTaskReturnType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule113,
            title: "The async test method must have a non-generic Task return type when no result is expected",
            messageFormat: "The async test method must have a non-generic Task return type when no result is expected, but the return type was '{0}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The async test method must have a non-generic Task return type when no result is expected.",
            helpLinkUri: HelpLinkPrefix + "AA0113.md");

        /// <summary>AA0114: The async test method must have a Task&lt;T&gt; return type when a result is expected.</summary>
        internal static readonly DiagnosticDescriptor TestMethodAsyncExpectedResultAndNonGenericTaskReturnType = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule114,
            title: "The async test method must have a Task&lt;T&gt; return type when a result is expected",
            messageFormat: "The async test method must have a Task&lt;T&gt; return type when a result is expected, but the return type was '{0}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The async test method must have a Task&lt;T&gt; return type when a result is expected.",
            helpLinkUri: HelpLinkPrefix + "AA0114.md");

        /// <summary>AA0115: The source type does not implement I(Async)Enumerable.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceSourceTypeNotIEnumerable = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule115,
            title: "The source type does not implement I(Async)Enumerable",
            messageFormat: "The source type '{0}' does not implement I(Async)Enumerable",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The source type must implement I(Async)Enumerable in order to provide test cases.",
            helpLinkUri: HelpLinkPrefix + "AA0115.md");

        /// <summary>AA0116: The source type does not have a default constructor.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceSourceTypeNoDefaultConstructor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule116,
            title: "The source type does not have a default constructor",
            messageFormat: "The source type '{0}' does not have a default constructor",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The source type must have a default constructor in order to provide test cases.",
            helpLinkUri: HelpLinkPrefix + "AA0116.md");

        /// <summary>AA0117: The specified source is not static.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceSourceIsNotStatic = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule117,
            title: "The specified source is not static",
            messageFormat: "The specified source '{0}' is not static",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The specified source must be static.",
            helpLinkUri: HelpLinkPrefix + "AA0117.md");

        /// <summary>AA0118: The number of parameters provided by the TestCaseSource does not match the number of parameters in the target method.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceMismatchInNumberOfParameters = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule118,
            title: "The number of parameters provided by the TestCaseSource does not match the number of parameters in the target method",
            messageFormat: "The TestCaseSource provides '{0}' parameter(s), but the target method expects '{1}' parameter(s)",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The number of parameters provided by the TestCaseSource must match the number of parameters in the target method.",
            helpLinkUri: HelpLinkPrefix + "AA0118.md");

        /// <summary>AA0119: The source specified by the TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceDoesNotReturnIEnumerable = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule119,
            title: "The source specified by the TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable",
            messageFormat: "The TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable. Instead it returns a '{0}'.",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The source specified by the TestCaseSource must return an I(Async)Enumerable or a type that implements I(Async)Enumerable.",
            helpLinkUri: HelpLinkPrefix + "AA0119.md");

        /// <summary>AA0120: The TestCaseSource provides parameters to a source - field or property - that expects no parameters.</summary>
        internal static readonly DiagnosticDescriptor TestCaseSourceSuppliesParametersToFieldOrProperty = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule120,
            title: "The TestCaseSource provides parameters to a source - field or property - that expects no parameters",
            messageFormat: "The TestCaseSource provides '{0}' parameter(s), but {1} cannot take parameters",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The TestCaseSource must not provide any parameters when the source is a field or a property.",
            helpLinkUri: HelpLinkPrefix + "AA0120.md");
    }
}

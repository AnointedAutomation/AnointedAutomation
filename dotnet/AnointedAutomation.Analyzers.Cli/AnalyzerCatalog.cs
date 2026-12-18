// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Finds the Anointed rules in the analyzer assembly and instantiates them. The tool carries the analyzers as a
    /// project reference, so a new rule reaches the tool without a line of tool code.
    /// </summary>
    internal static class AnalyzerCatalog
    {
        private static readonly string[] RuleIdValues =
        {
            DiagnosticIds.Rule1,
            DiagnosticIds.Rule2,
            DiagnosticIds.Rule3,
            DiagnosticIds.Rule4,
            DiagnosticIds.Rule5,
            DiagnosticIds.Rule6,
            DiagnosticIds.Rule7
        };

        /// <summary>
        /// Gets the rule ids the tool accepts in <c>--rules</c>, in order.
        /// </summary>
        public static IReadOnlyList<string> RuleIds => RuleIdValues;

        /// <summary>
        /// Decides whether an id is an Anointed rule.
        /// </summary>
        /// <param name="id">The id, in upper case.</param>
        /// <returns>True when the analyzer package defines the rule.</returns>
        public static bool IsRuleId(string id)
        {
            foreach (string known in RuleIdValues)
            {
                if (string.Equals(known, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Instantiates every analyzer in the AnointedAutomation.Analyzers assembly that is marked for C#.
        /// </summary>
        /// <returns>The analyzers.</returns>
        public static ImmutableArray<DiagnosticAnalyzer> CreateAnalyzers()
        {
            ImmutableArray<DiagnosticAnalyzer>.Builder analyzers = ImmutableArray.CreateBuilder<DiagnosticAnalyzer>();
            Assembly assembly = typeof(DiagnosticIds).Assembly;
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(DiagnosticAnalyzer).IsAssignableFrom(type))
                {
                    continue;
                }

                DiagnosticAnalyzerAttribute? attribute = type.GetCustomAttribute<DiagnosticAnalyzerAttribute>();
                if (attribute == null || !attribute.Languages.Contains(LanguageNames.CSharp))
                {
                    continue;
                }

                object? instance = Activator.CreateInstance(type);
                DiagnosticAnalyzer? analyzer = instance as DiagnosticAnalyzer;
                if (analyzer != null)
                {
                    analyzers.Add(analyzer);
                }
            }

            return analyzers.ToImmutable();
        }

        /// <summary>
        /// Selects the analyzers that report at least one of the requested rules.
        /// </summary>
        /// <param name="analyzers">Every analyzer.</param>
        /// <param name="ruleIds">The requested rules; empty means every rule.</param>
        /// <returns>The selected analyzers.</returns>
        public static ImmutableArray<DiagnosticAnalyzer> Select(ImmutableArray<DiagnosticAnalyzer> analyzers, IReadOnlyList<string> ruleIds)
        {
            if (ruleIds.Count == 0)
            {
                return analyzers;
            }

            ImmutableArray<DiagnosticAnalyzer>.Builder selected = ImmutableArray.CreateBuilder<DiagnosticAnalyzer>();
            foreach (DiagnosticAnalyzer analyzer in analyzers)
            {
                foreach (DiagnosticDescriptor descriptor in analyzer.SupportedDiagnostics)
                {
                    if (ruleIds.Contains(descriptor.Id))
                    {
                        selected.Add(analyzer);
                        break;
                    }
                }
            }

            return selected.ToImmutable();
        }

        /// <summary>
        /// Describes the rules the selected analyzers report, for the SARIF rule list.
        /// </summary>
        /// <param name="analyzers">The selected analyzers.</param>
        /// <returns>The descriptors, one per id, in no particular order.</returns>
        public static IReadOnlyList<DiagnosticDescriptor> DescribeRules(ImmutableArray<DiagnosticAnalyzer> analyzers)
        {
            List<DiagnosticDescriptor> descriptors = new List<DiagnosticDescriptor>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DiagnosticAnalyzer analyzer in analyzers)
            {
                foreach (DiagnosticDescriptor descriptor in analyzer.SupportedDiagnostics)
                {
                    if (seen.Add(descriptor.Id))
                    {
                        descriptors.Add(descriptor);
                    }
                }
            }

            return descriptors;
        }
    }
}

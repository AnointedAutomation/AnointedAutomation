// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/DiagnosticsHelper.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.Helpers
{
    internal static class DiagnosticsHelper
    {
        public static bool LastArgumentIsNonParamsArray(ImmutableArray<IArgumentOperation> arguments)
        {
            return arguments[arguments.Length - 1].ArgumentKind != ArgumentKind.ParamArray;
        }

        public static ImmutableDictionary<string, string?> GetProperties(string methodName, ImmutableArray<IArgumentOperation> arguments)
        {
            bool argsIsArray = LastArgumentIsNonParamsArray(arguments);
            bool isEmptyCandidate = IsEmptyCandidate(arguments[0]);
            return new Dictionary<string, string?>
            {
                [AnalyzerPropertyKeys.ModelName] = methodName,
                [AnalyzerPropertyKeys.ArgsIsArray] = argsIsArray ? "ArgsIsArray" : string.Empty,
                [AnalyzerPropertyKeys.IsEmptyCandidate] = isEmptyCandidate ? "IsEmpty" : string.Empty
            }.ToImmutableDictionary();
        }

        private static bool IsEmptyCandidate(IArgumentOperation argumentOperation)
        {
            IOperation? operation = argumentOperation.Value;

            if (operation is IConversionOperation conversionOperation)
            {
                operation = conversionOperation.Operand;
            }

            if (IsEmptyLiteral(operation))
            {
                return true;
            }

            ISymbol? symbol = GetSymbol(operation);
            if (symbol == null)
            {
                return false;
            }

            ITypeSymbol? type = operation.Type;
            if (type == null || !string.Equals(symbol.Name, "Empty", StringComparison.Ordinal))
            {
                return false;
            }

            if (type is IArrayTypeSymbol)
            {
                return true;
            }

            SpecialType specialType = type.SpecialType;
            if (specialType == SpecialType.System_String
                || specialType == SpecialType.System_Collections_IEnumerable
                || type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            {
                return true;
            }

            string? typeString = type.ToString();
            if (string.Equals(typeString, "System.Guid", StringComparison.Ordinal)
                || string.Equals(typeString, "System.IO.DirectoryInfo", StringComparison.Ordinal))
            {
                return true;
            }

            if (type is INamedTypeSymbol namedType && namedType.MemberNames.Contains("Count"))
            {
                return true;
            }

            return false;
        }

        private static bool IsEmptyLiteral(IOperation? operation)
        {
            return operation is ILiteralOperation literalOperation
                && literalOperation.ConstantValue.HasValue
                && literalOperation.ConstantValue.Value is string s
                && string.IsNullOrEmpty(s);
        }

        private static ISymbol? GetSymbol(IOperation operation)
        {
            if (operation is IInvocationOperation invocationOperation
                && invocationOperation.Instance == null
                && invocationOperation.Arguments.Length == 0)
            {
                return invocationOperation.TargetMethod;
            }

            if (operation is IMemberReferenceOperation memberReference
                && memberReference.Instance == null)
            {
                return memberReference.Member;
            }

            return null;
        }
    }
}

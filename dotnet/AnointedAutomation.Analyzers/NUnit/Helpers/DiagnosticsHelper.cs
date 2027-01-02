// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/DiagnosticsHelper.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;

using NUnitPropertyKeys = AnointedAutomation.Analyzers.NUnit.Constants.AnalyzerPropertyKeys;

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
                [NUnitPropertyKeys.ModelName] = methodName,
                [NUnitPropertyKeys.ArgsIsArray] = argsIsArray ? "ArgsIsArray" : string.Empty,
                [NUnitPropertyKeys.IsEmptyCandidate] = isEmptyCandidate ? "IsEmpty" : string.Empty
            }.ToImmutableDictionary();
        }

        private static bool IsEmptyCandidate(IArgumentOperation argumentOperation)
        {
            IOperation? operation = argumentOperation.Value;

            if (operation is IConversionOperation conversionOperation)
            {
                operation = conversionOperation.Operand;
            }

            if (operation == null)
            {
                return false;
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

            return IsEmptyType(operation, symbol);
        }

        private static bool IsEmptyType(IOperation operation, ISymbol symbol)
        {
            ITypeSymbol? type = operation.Type;
            if (type == null || !string.Equals(symbol.Name, "Empty", StringComparison.Ordinal))
            {
                return false;
            }

            if (type is IArrayTypeSymbol)
            {
                return true;
            }

            if (type.SpecialType == SpecialType.System_String
                || type.SpecialType == SpecialType.System_Collections_IEnumerable
                || type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            {
                return true;
            }

            if (IsGuidOrDirectoryInfo(type))
            {
                return true;
            }

            return type is INamedTypeSymbol namedType && namedType.MemberNames.Contains("Count");
        }

        private static bool IsGuidOrDirectoryInfo(ITypeSymbol type)
        {
            string? typeString = type.ToString();
            return string.Equals(typeString, "System.Guid", StringComparison.Ordinal)
                || string.Equals(typeString, "System.IO.DirectoryInfo", StringComparison.Ordinal);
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

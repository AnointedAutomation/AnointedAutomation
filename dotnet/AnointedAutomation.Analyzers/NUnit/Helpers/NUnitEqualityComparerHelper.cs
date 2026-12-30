// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Helpers/NUnitEqualityComparerHelper.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class NUnitEqualityComparerHelper
    {
        public static bool CanBeEqual(
            ITypeSymbol? actualType,
            ITypeSymbol? expectedType,
            Compilation compilation,
            ImmutableHashSet<(ITypeSymbol, ITypeSymbol)>? checkedTypes = null)
        {
            if (actualType == null
                || actualType.TypeKind == TypeKind.Error
                || expectedType == null
                || expectedType.TypeKind == TypeKind.Error)
            {
                return true;
            }

            if (actualType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                actualType = ((INamedTypeSymbol)actualType).TypeArguments[0];
            }

            if (expectedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                expectedType = ((INamedTypeSymbol)expectedType).TypeArguments[0];
            }

            Conversion conversion = compilation.ClassifyConversion(actualType, expectedType);

            if (conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing || conversion.IsUnboxing)
            {
                return true;
            }

            if (conversion.IsNumeric)
            {
                return true;
            }

            if (checkedTypes == null)
            {
                checkedTypes = ImmutableHashSet<(ITypeSymbol, ITypeSymbol)>.Empty;
            }

            if (checkedTypes.Contains((actualType, expectedType)))
            {
                return false;
            }

            checkedTypes = checkedTypes.Add((actualType, expectedType));

            string actualFullName = actualType.GetFullMetadataName();
            string expectedFullName = expectedType.GetFullMetadataName();

            if (actualType is INamedTypeSymbol namedActualType
                && expectedType is INamedTypeSymbol namedExpectedType)
            {
                if (IsTuple(actualFullName) && IsTuple(expectedFullName))
                {
                    return namedActualType.TypeArguments.Length == namedExpectedType.TypeArguments.Length
                        && Enumerable.Range(0, namedActualType.TypeArguments.Length).All(i =>
                            CanBeEqual(namedActualType.TypeArguments[i], namedExpectedType.TypeArguments[i],
                                compilation, checkedTypes));
                }

                if (namedActualType.IsTupleType && namedExpectedType.IsTupleType)
                {
                    return namedActualType.TupleElements.Length == namedExpectedType.TupleElements.Length
                        && Enumerable.Range(0, namedActualType.TupleElements.Length).All(i =>
                            CanBeEqual(namedActualType.TupleElements[i].Type, namedExpectedType.TupleElements[i].Type,
                                compilation, checkedTypes));
                }

                ITypeSymbol? actualKeyType = null;
                ITypeSymbol? actualValueType = null;
                ITypeSymbol? expectedKeyType = null;
                ITypeSymbol? expectedValueType = null;
                bool actualIsDictionary = IsDictionary(namedActualType, actualFullName, out actualKeyType, out actualValueType);
                bool expectedIsDictionary = IsDictionary(namedExpectedType, expectedFullName, out expectedKeyType, out expectedValueType);

                if (actualIsDictionary && expectedIsDictionary && actualKeyType != null && expectedKeyType != null)
                {
                    Conversion keysConversion = compilation.ClassifyConversion(actualKeyType, expectedKeyType);
                    bool keysMatching = keysConversion.IsIdentity || keysConversion.IsReference;

                    return keysMatching && CanBeEqual(actualValueType, expectedValueType, compilation, checkedTypes);
                }

                if (IsKeyValuePair(namedActualType, actualFullName, out ITypeSymbol? actualKeyType2, out ITypeSymbol? actualValueType2)
                    && IsKeyValuePair(namedExpectedType, expectedFullName, out ITypeSymbol? expectedKeyType2, out ITypeSymbol? expectedValueType2))
                {
                    return CanBeEqual(actualKeyType2, expectedKeyType2, compilation, checkedTypes)
                        && CanBeEqual(actualValueType2, expectedValueType2, compilation, checkedTypes);
                }

                if (IsUri(actualFullName) && expectedType.SpecialType == SpecialType.System_String)
                {
                    return true;
                }
            }

            if (actualType.IsIEnumerable(out ITypeSymbol? actualElementType) && expectedType.IsIEnumerable(out ITypeSymbol? expectedElementType))
            {
                if (actualElementType == null || expectedElementType == null)
                {
                    return true;
                }

                if (CanBeEqual(actualElementType, expectedElementType, compilation, checkedTypes))
                {
                    return true;
                }
            }

            if (IsStream(actualType, actualFullName) && IsStream(expectedType, expectedFullName))
            {
                return true;
            }

            if (IsIEquatable(actualType, expectedType) || IsIEquatable(expectedType, actualType))
            {
                return true;
            }

            return false;
        }

        private static bool IsStream(ITypeSymbol typeSymbol, string fullName)
        {
            const string streamFullName = "System.IO.Stream";

            return string.Equals(fullName, streamFullName, StringComparison.Ordinal)
                || typeSymbol.GetAllBaseTypes().Any(t => string.Equals(t.GetFullMetadataName(), streamFullName, StringComparison.Ordinal));
        }

        private static bool IsKeyValuePair(INamedTypeSymbol typeSymbol, string fullSymbolName,
            out ITypeSymbol? keyType, out ITypeSymbol? valueType)
        {
            const string keyValuePairFullName = "System.Collections.Generic.KeyValuePair`2";

            if (typeSymbol.TypeArguments.Length == 2
                && string.Equals(fullSymbolName, keyValuePairFullName, StringComparison.Ordinal))
            {
                keyType = typeSymbol.TypeArguments[0];
                valueType = typeSymbol.TypeArguments[1];
                return true;
            }

            keyType = null;
            valueType = null;
            return false;
        }

        private static bool IsDictionary(INamedTypeSymbol typeSymbol, string fullSymbolName,
            out ITypeSymbol? keyType, out ITypeSymbol? valueType)
        {
            const string dictionaryFullName = "System.Collections.Generic.Dictionary`2";

            if (typeSymbol.TypeArguments.Length == 2
                && string.Equals(fullSymbolName, dictionaryFullName, StringComparison.Ordinal))
            {
                keyType = typeSymbol.TypeArguments[0];
                valueType = typeSymbol.TypeArguments[1];
                return true;
            }

            keyType = null;
            valueType = null;
            return false;
        }

        private static bool IsTuple(string fullName)
        {
            return fullName.StartsWith("System.Tuple`", StringComparison.Ordinal);
        }

        private static bool IsUri(string fullName)
        {
            return fullName.Equals("System.Uri", StringComparison.Ordinal);
        }

        private static bool IsIEquatable(ITypeSymbol typeSymbol, ITypeSymbol equatableTypeArguments)
        {
            return typeSymbol.AllInterfaces.Any(i => i.TypeArguments.Length == 1
                && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], equatableTypeArguments)
                && string.Equals(i.GetFullMetadataName(), "System.IEquatable`1", StringComparison.Ordinal));
        }
    }
}

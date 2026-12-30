// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/NUnitParamAttributeTypeConversions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit.Helpers
{
    internal static class NUnitParamAttributeTypeConversions
    {
        public static bool CanConvert(ITypeSymbol valueType, ITypeSymbol targetType)
        {
            if (SymbolEqualityComparer.Default.Equals(targetType, valueType))
            {
                return true;
            }

            return CanConvert(valueType.SpecialType, targetType.SpecialType);
        }

        public static bool CanConvert(SpecialType valueType, SpecialType targetType)
        {
            if (valueType == targetType)
            {
                return true;
            }

            if (IsNumericTarget(targetType))
            {
                return valueType == SpecialType.System_Int32;
            }

            if (targetType == SpecialType.System_Decimal)
            {
                return valueType == SpecialType.System_Int32
                    || valueType == SpecialType.System_Double
                    || valueType == SpecialType.System_String;
            }

            if (targetType == SpecialType.System_DateTime)
            {
                return valueType == SpecialType.System_String;
            }

            return false;
        }

        private static bool IsNumericTarget(SpecialType targetType)
        {
            return targetType == SpecialType.System_Int16
                || targetType == SpecialType.System_Byte
                || targetType == SpecialType.System_SByte
                || targetType == SpecialType.System_Int64
                || targetType == SpecialType.System_Double;
        }
    }
}

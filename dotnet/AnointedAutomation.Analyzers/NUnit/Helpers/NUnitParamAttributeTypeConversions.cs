// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/NUnitParamAttributeTypeConversions.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class NUnitParamAttributeTypeConversions
    {
        /// <summary>
        /// Checks if a conversion is possible from the value type to the target type.
        /// </summary>
        /// <remarks>
        /// Based upon the conversions supported by NUnit's ParamAttributeTypeConversions.
        /// </remarks>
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

            if (IsInt32ConvertibleTarget(targetType))
            {
                return valueType == SpecialType.System_Int32;
            }

            if (targetType == SpecialType.System_Decimal)
            {
                return IsDecimalConvertibleSource(valueType);
            }

            if (targetType == SpecialType.System_DateTime)
            {
                return valueType == SpecialType.System_String;
            }

            // Ignoring TypeDescriptors
            return false;
        }

        private static bool IsInt32ConvertibleTarget(SpecialType targetType)
        {
            return targetType == SpecialType.System_Int16
                || targetType == SpecialType.System_Byte
                || targetType == SpecialType.System_SByte
                || targetType == SpecialType.System_Int64
                || targetType == SpecialType.System_Double;
        }

        private static bool IsDecimalConvertibleSource(SpecialType valueType)
        {
            return valueType == SpecialType.System_Int32
                || valueType == SpecialType.System_Double
                || valueType == SpecialType.System_String;
        }
    }
}

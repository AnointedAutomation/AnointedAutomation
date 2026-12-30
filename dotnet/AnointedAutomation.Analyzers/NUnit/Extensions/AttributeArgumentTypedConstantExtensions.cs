// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/AttributeArgumentTypedConstantExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class AttributeArgumentTypedConstantExtensions
    {
        #region CanAssignTo

        private static readonly IReadOnlyList<Type> ConvertibleTypes = new List<Type>
        {
            typeof(short),
            typeof(byte),
            typeof(long),
            typeof(sbyte),
            typeof(double),
            typeof(decimal),
            typeof(DateTime),
        };

        private static readonly List<(string fullName, Lazy<TypeConverter>? typeConverter)> IntrinsicTypeConverters =
            new()
            {
                ("System.Boolean", new Lazy<TypeConverter>(() => new BooleanConverter())),
                ("System.Byte", new Lazy<TypeConverter>(() => new ByteConverter())),
                ("System.SByte", new Lazy<TypeConverter>(() => new SByteConverter())),
                ("System.Char", new Lazy<TypeConverter>(() => new CharConverter())),
                ("System.Double", new Lazy<TypeConverter>(() => new DoubleConverter())),
                ("System.String", new Lazy<TypeConverter>(() => new StringConverter())),
                ("System.Int32", new Lazy<TypeConverter>(() => new Int32Converter())),
                ("System.Int16", new Lazy<TypeConverter>(() => new Int16Converter())),
                ("System.Int64", new Lazy<TypeConverter>(() => new Int64Converter())),
                ("System.Int128", null),
                ("System.Half", null),
                ("System.Single", new Lazy<TypeConverter>(() => new SingleConverter())),
                ("System.UInt16", new Lazy<TypeConverter>(() => new UInt16Converter())),
                ("System.UInt32", new Lazy<TypeConverter>(() => new UInt32Converter())),
                ("System.UInt64", new Lazy<TypeConverter>(() => new UInt64Converter())),
                ("System.Globalization.CultureInfo", null),
                ("System.DateTime", new Lazy<TypeConverter>(() => new DateTimeConverter())),
                ("System.DateTimeOffset", new Lazy<TypeConverter>(() => new DateTimeOffsetConverter())),
                ("System.DateOnly", null),
                ("System.Decimal", new Lazy<TypeConverter>(() => new DecimalConverter())),
                ("System.TimeOnly", null),
                ("System.TimeSpan", new Lazy<TypeConverter>(() => new TimeSpanConverter())),
                ("System.Guid", new Lazy<TypeConverter>(() => new GuidConverter())),
                ("System.Uri", new Lazy<TypeConverter>(() => new UriTypeConverter())),
                ("System.Version", null)
            };

        internal static bool CanAssignTo(this TypedConstant @this, ITypeSymbol target, Compilation compilation,
            bool allowImplicitConversion = false,
            bool allowEnumToUnderlyingTypeConversion = false,
            bool suppressNullableWarning = false)
        {
            object? argumentValue = GetValue(@this);

            ITypeSymbol? argumentType = @this.Type;
            ITypeSymbol? targetType = target;

            if (target == null)
            {
                return false;
            }

            INamedTypeSymbol? namedTargetType = targetType as INamedTypeSymbol;

            if (targetType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                namedTargetType != null)
            {
                targetType = namedTargetType.TypeArguments[0];
            }

            if (argumentType?.TypeKind == TypeKind.Array && argumentType is IArrayTypeSymbol argumentArrayType)
            {
                if (targetType.TypeKind == TypeKind.Array && targetType is IArrayTypeSymbol targetArrayType)
                {
                    argumentType = argumentArrayType.ElementType;
                    targetType = targetArrayType.ElementType;
                }
                else if (namedTargetType != null && namedTargetType.IsGenericType)
                {
                    if (IsEnumerable(targetType))
                    {
                        argumentType = argumentArrayType.ElementType;
                        targetType = namedTargetType.TypeArguments[0];
                    }
                }
            }

            if (allowEnumToUnderlyingTypeConversion && targetType.TypeKind == TypeKind.Enum)
            {
                targetType = (targetType as INamedTypeSymbol)?.EnumUnderlyingType;
            }

            if (targetType == null)
            {
                return false;
            }

            ITypeParameterSymbol? typeParameter = targetType as ITypeParameterSymbol;

            if (argumentValue == null)
            {
                if (
                    (target.IsReferenceType && (target.NullableAnnotation != NullableAnnotation.NotAnnotated || suppressNullableWarning))
                    || target.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                {
                    return true;
                }

                if (typeParameter != null)
                {
                    if (typeParameter.HasValueTypeConstraint ||
                        typeParameter.HasNotNullConstraint ||
                        (typeParameter.HasReferenceTypeConstraint && typeParameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.NotAnnotated))
                    {
                        return false;
                    }

                    return true;
                }
            }
            else
            {
                if (allowEnumToUnderlyingTypeConversion && argumentType?.TypeKind == TypeKind.Enum)
                {
                    argumentType = (argumentType as INamedTypeSymbol)?.EnumUnderlyingType;
                }

                if (argumentType == null)
                {
                    return false;
                }

                if (typeParameter != null)
                {
                    if ((typeParameter.HasReferenceTypeConstraint && !argumentType.IsReferenceType) ||
                        (typeParameter.HasValueTypeConstraint && argumentType.IsReferenceType))
                    {
                        return false;
                    }

                    return true;
                }

                if (targetType.IsAssignableFrom(argumentType)
                    || (allowImplicitConversion && HasBuiltInImplicitConversion(argumentType, targetType, compilation)))
                {
                    return true;
                }
                else
                {
                    bool canConvert = false;

                    SpecialType targetSpecialType = targetType.SpecialType;
                    if (targetSpecialType == SpecialType.System_Int16 ||
                        targetSpecialType == SpecialType.System_Byte ||
                        targetSpecialType == SpecialType.System_SByte ||
                        targetSpecialType == SpecialType.System_Int64 ||
                        targetSpecialType == SpecialType.System_Double)
                    {
                        canConvert = argumentType.SpecialType == SpecialType.System_Int32;
                    }
                    else if (targetSpecialType == SpecialType.System_Decimal)
                    {
                        canConvert = argumentType.SpecialType == SpecialType.System_Double ||
                            argumentType.SpecialType == SpecialType.System_String ||
                            argumentType.SpecialType == SpecialType.System_Int32;
                    }
                    else if (targetSpecialType == SpecialType.System_DateTime)
                    {
                        canConvert = argumentType.SpecialType == SpecialType.System_String;
                    }

                    if (canConvert)
                    {
                        return TryChangeType(targetType, argumentValue);
                    }
                }
            }

            return CanBeTranslatedByTypeConverter(targetType, argumentValue, compilation);
        }

        private static object? GetValue(TypedConstant typedConstant)
        {
            if (typedConstant.IsNull)
            {
                return null;
            }

            return typedConstant.Kind == TypedConstantKind.Array
                ? typedConstant.Values
                : typedConstant.Value;
        }

        private static bool IsEnumerable(ITypeSymbol typeSymbol)
        {
            SpecialType specialType = typeSymbol.OriginalDefinition.SpecialType;
            return specialType == SpecialType.System_Collections_Generic_IEnumerable_T ||
                specialType == SpecialType.System_Collections_Generic_ICollection_T ||
                specialType == SpecialType.System_Collections_Generic_IList_T ||
                specialType == SpecialType.System_Collections_Generic_IReadOnlyList_T ||
                specialType == SpecialType.System_Collections_Generic_IReadOnlyCollection_T;
        }

        private static bool TryChangeType(ITypeSymbol targetTypeSymbol, object argumentValue)
        {
            string typeName = targetTypeSymbol.GetFullMetadataName();
            Type? targetType = ConvertibleTypes.FirstOrDefault(t => string.Equals(t.FullName, typeName, StringComparison.Ordinal));

            if (targetType == null)
            {
                return false;
            }

            try
            {
                Convert.ChangeType(argumentValue, targetType, CultureInfo.InvariantCulture);
                return true;
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static bool HasBuiltInImplicitConversion(ITypeSymbol argumentType, ITypeSymbol targetType, Compilation compilation)
        {
            Conversion conversion = compilation.ClassifyConversion(argumentType, targetType);
            return conversion.IsImplicit && !conversion.IsUserDefined;
        }

        private static bool CanBeTranslatedByTypeConverter(
            ITypeSymbol targetTypeSymbol,
            object? argumentValue,
            Compilation compilation)
        {
            string typeName = targetTypeSymbol.GetFullMetadataName();
            (string fullName, Lazy<TypeConverter>? typeConverter) targetType = IntrinsicTypeConverters.FirstOrDefault(t => string.Equals(t.fullName, typeName, StringComparison.Ordinal));

            if (targetType.fullName != null)
            {
                if (argumentValue != null)
                {
                    if (targetType.typeConverter == null)
                    {
                        return argumentValue is string;
                    }

                    Lazy<TypeConverter>? converter = targetType.typeConverter;
                    if (converter != null && converter.Value.CanConvertFrom(argumentValue.GetType()))
                    {
                        try
                        {
                            converter.Value.ConvertFrom(null, CultureInfo.InvariantCulture, argumentValue);
                            return true;
                        }
                        catch (Exception)
                        {
                            return false;
                        }
                    }
                }
            }
            else
            {
                if (compilation.GetTypeByMetadataName(typeof(TypeConverterAttribute).FullName!) is { } typeConverterAttribute
                    && targetTypeSymbol.GetAllAttributes().Any(data => SymbolEqualityComparer.Default.Equals(typeConverterAttribute, data.AttributeClass)))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        internal static ImmutableArray<TypedConstant> AdjustArguments(this ImmutableArray<TypedConstant> attributePositionalArguments)
        {
            if (attributePositionalArguments.Length == 1
                && attributePositionalArguments[0] is { Kind: TypedConstantKind.Array } arrayArgument
                && arrayArgument.Type is IArrayTypeSymbol arrayType
                && arrayType.ElementType.SpecialType == SpecialType.System_Object)
            {
                if (arrayArgument.IsNull)
                {
                    return ImmutableArray.Create(default(TypedConstant));
                }
                else
                {
                    return arrayArgument.Values;
                }
            }

            return attributePositionalArguments;
        }
    }
}

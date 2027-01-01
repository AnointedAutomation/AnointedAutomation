// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Extensions/AttributeArgumentTypedConstantExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class AttributeArgumentTypedConstantExtensions
    {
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
                ("System.Int128", null),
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
            if (target == null)
            {
                return false;
            }

            object? argumentValue = GetValue(@this);
            ITypeSymbol? argumentType = @this.Type;
            ITypeSymbol? targetType = target;

            (argumentType, targetType) = ResolveTargetTypes(target, argumentType, targetType, allowEnumToUnderlyingTypeConversion);

            if (targetType == null)
            {
                return false;
            }

            ITypeParameterSymbol? typeParameter = targetType as ITypeParameterSymbol;

            if (argumentValue == null)
            {
                bool? nullResult = TryAssignNullArgument(target, suppressNullableWarning, typeParameter);
                if (nullResult is { } decided)
                {
                    return decided;
                }

                return CanBeTranslatedByTypeConverter(targetType, null, compilation);
            }

            argumentType = ResolveEnumArgumentType(argumentType, allowEnumToUnderlyingTypeConversion);

            if (argumentType == null)
            {
                return false;
            }

            if (typeParameter != null)
            {
                return CanAssignToTypeParameter(argumentType, typeParameter);
            }

            if (TypesAreAssignable(argumentType, targetType, allowImplicitConversion, compilation))
            {
                return true;
            }

            if (CanConvertSpecialTypes(targetType, argumentType))
            {
                return TryChangeType(targetType, argumentValue) == null;
            }

            return CanBeTranslatedByTypeConverter(targetType, argumentValue, compilation);
        }

        private static bool TypesAreAssignable(ITypeSymbol argumentType, ITypeSymbol targetType, bool allowImplicitConversion, Compilation compilation)
        {
            return targetType.IsAssignableFrom(argumentType)
                || (allowImplicitConversion && HasBuiltInImplicitConversion(argumentType, targetType, compilation));
        }

        private static (ITypeSymbol? argumentType, ITypeSymbol? targetType) ResolveTargetTypes(
            ITypeSymbol target,
            ITypeSymbol? argumentType,
            ITypeSymbol? targetType,
            bool allowEnumToUnderlyingTypeConversion)
        {
            (targetType, INamedTypeSymbol? namedTargetType) = TryUnwrapNullable(target, targetType);
            (argumentType, targetType) = ResolveArrayElementTypes(argumentType, targetType, namedTargetType);
            targetType = ResolveEnumTarget(targetType, allowEnumToUnderlyingTypeConversion);
            return (argumentType, targetType);
        }

        private static (ITypeSymbol? targetType, INamedTypeSymbol? namedTargetType) TryUnwrapNullable(ITypeSymbol target, ITypeSymbol? targetType)
        {
            if (targetType == null)
            {
                return (targetType, null);
            }

            INamedTypeSymbol? namedTargetType = targetType as INamedTypeSymbol;

            if (target.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && namedTargetType != null)
            {
                targetType = namedTargetType.TypeArguments[0];
            }

            return (targetType, namedTargetType);
        }

        private static (ITypeSymbol? argumentType, ITypeSymbol? targetType) ResolveArrayElementTypes(ITypeSymbol? argumentType, ITypeSymbol? targetType, INamedTypeSymbol? namedTargetType)
        {
            if (argumentType != null && argumentType.TypeKind == TypeKind.Array && argumentType is IArrayTypeSymbol argumentArrayType)
            {
                if (targetType != null && targetType.TypeKind == TypeKind.Array && targetType is IArrayTypeSymbol targetArrayType)
                {
                    argumentType = argumentArrayType.ElementType;
                    targetType = targetArrayType.ElementType;
                }
                else if (IsEnumerableTarget(namedTargetType, targetType))
                {
                    argumentType = argumentArrayType.ElementType;
                    targetType = namedTargetType!.TypeArguments[0];
                }
            }

            return (argumentType, targetType);
        }

        private static bool IsEnumerableTarget(INamedTypeSymbol? namedTargetType, ITypeSymbol? targetType)
        {
            return namedTargetType != null && namedTargetType.IsGenericType && targetType != null && IsEnumerable(targetType);
        }

        private static ITypeSymbol? ResolveEnumTarget(ITypeSymbol? targetType, bool allowEnumToUnderlyingTypeConversion)
        {
            if (allowEnumToUnderlyingTypeConversion && targetType is { TypeKind: TypeKind.Enum } targetEnum)
            {
                INamedTypeSymbol? namedTarget = targetEnum as INamedTypeSymbol;
                targetType = namedTarget == null ? null : namedTarget.EnumUnderlyingType;
            }

            return targetType;
        }

        private static bool? TryAssignNullArgument(ITypeSymbol target, bool suppressNullableWarning, ITypeParameterSymbol? typeParameter)
        {
            if ((target.IsReferenceType && (target.NullableAnnotation != NullableAnnotation.NotAnnotated || suppressNullableWarning))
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

            return null;
        }

        private static bool CanAssignToTypeParameter(ITypeSymbol argumentType, ITypeParameterSymbol typeParameter)
        {
            if ((typeParameter.HasReferenceTypeConstraint && !argumentType.IsReferenceType)
                || (typeParameter.HasValueTypeConstraint && argumentType.IsReferenceType))
            {
                return false;
            }

            return true;
        }

        private static ITypeSymbol? ResolveEnumArgumentType(ITypeSymbol? argumentType, bool allowEnumToUnderlyingTypeConversion)
        {
            if (allowEnumToUnderlyingTypeConversion && argumentType is { TypeKind: TypeKind.Enum } argumentEnum)
            {
                INamedTypeSymbol? namedArgument = argumentEnum as INamedTypeSymbol;
                return namedArgument == null ? null : namedArgument.EnumUnderlyingType;
            }

            return argumentType;
        }

        private static bool CanConvertSpecialTypes(ITypeSymbol targetType, ITypeSymbol argumentType)
        {
            SpecialType targetSpecialType = targetType.SpecialType;
            if (targetSpecialType == SpecialType.System_Int16
                || targetSpecialType == SpecialType.System_Byte
                || targetSpecialType == SpecialType.System_Int64
                || targetSpecialType == SpecialType.System_SByte
                || targetSpecialType == SpecialType.System_Double)
            {
                return argumentType.SpecialType == SpecialType.System_Int32;
            }

            if (targetType.SpecialType == SpecialType.System_Decimal)
            {
                return argumentType.SpecialType == SpecialType.System_Double
                    || argumentType.SpecialType == SpecialType.System_String
                    || argumentType.SpecialType == SpecialType.System_Int32;
            }

            return targetType.SpecialType == SpecialType.System_DateTime
                && argumentType.SpecialType == SpecialType.System_String;
        }

        private static object? GetValue(TypedConstant typedConstant)
        {
            if (typedConstant.IsNull)
            {
                return null;
            }

            if (typedConstant.Kind == TypedConstantKind.Array)
            {
                return typedConstant.Values;
            }

            return typedConstant.Value;
        }

        private static bool IsEnumerable(ITypeSymbol typeSymbol)
        {
            SpecialType specialType = typeSymbol.OriginalDefinition.SpecialType;
            return specialType == SpecialType.System_Collections_Generic_IEnumerable_T
                || specialType == SpecialType.System_Collections_Generic_ICollection_T
                || specialType == SpecialType.System_Collections_Generic_IList_T
                || specialType == SpecialType.System_Collections_Generic_IReadOnlyList_T
                || specialType == SpecialType.System_Collections_Generic_IReadOnlyCollection_T;
        }

        private static Exception? TryChangeType(ITypeSymbol targetTypeSymbol, object argumentValue)
        {
            string typeName = targetTypeSymbol.GetFullMetadataName();
            Type? targetType = ConvertibleTypes.FirstOrDefault(t => string.Equals(t.FullName, typeName, StringComparison.Ordinal));

            if (targetType == null)
            {
                return new InvalidOperationException($"No conversion type for '{typeName}'.");
            }

            try
            {
                Convert.ChangeType(argumentValue, targetType, CultureInfo.InvariantCulture);
                return null;
            }
            catch (InvalidCastException exception)
            {
                return exception;
            }
            catch (FormatException exception)
            {
                return exception;
            }
            catch (OverflowException exception)
            {
                return exception;
            }
        }

        private static bool HasBuiltInImplicitConversion(ITypeSymbol argumentType, ITypeSymbol targetType, Compilation compilation)
        {
            Conversion conversion = compilation.ClassifyConversion(argumentType, targetType);
            return conversion.IsImplicit && !conversion.IsUserDefined;
        }

        private static Exception? TryConvertValue(TypeConverter typeConverter, object argumentValue)
        {
            try
            {
                typeConverter.ConvertFrom(null, CultureInfo.InvariantCulture, argumentValue);
                return null;
            }
            catch (InvalidCastException exception)
            {
                return exception;
            }
            catch (FormatException exception)
            {
                return exception;
            }
            catch (OverflowException exception)
            {
                return exception;
            }
            catch (ArgumentException exception)
            {
                return exception;
            }
        }

        private static bool CanBeTranslatedByTypeConverter(
            ITypeSymbol targetTypeSymbol,
            object? argumentValue,
            Compilation compilation)
        {
            string typeName = targetTypeSymbol.GetFullMetadataName();
            (string fullName, Lazy<TypeConverter>? typeConverter) targetType = IntrinsicTypeConverters.FirstOrDefault(t => string.Equals(t.fullName, typeName, StringComparison.Ordinal));

            if (targetType != default)
            {
                if (argumentValue != null)
                {
                    if (targetType.typeConverter == null)
                    {
                        return argumentValue is string;
                    }

                    TypeConverter converter = targetType.typeConverter.Value;
                    if (converter.CanConvertFrom(argumentValue.GetType()))
                    {
                        return TryConvertValue(converter, argumentValue) == null;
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

                return arrayArgument.Values;
            }

            return attributePositionalArguments;
        }
    }
}

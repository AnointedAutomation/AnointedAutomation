// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Reflection;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>A typed Snowflake parameter that can be applied to an ADO.NET parameter.</summary>
public sealed class SnowflakeParameter
{
    /// <summary>Creates a typed parameter.</summary>
    /// <param name="name">Parameter name including the provider prefix.</param>
    /// <param name="type">Snowflake type; must not be Unknown.</param>
    /// <param name="value">Value, or null for DBNull when a type is explicit.</param>
    /// <param name="size">Optional provider size; must be positive when supplied.</param>
    /// <param name="precision">Optional numeric precision; must be positive when supplied.</param>
    /// <param name="scale">Optional numeric scale; must not exceed precision.</param>
    /// <param name="typeName">Optional provider-specific type name such as VARIANT.</param>
    public SnowflakeParameter(
        string name,
        SnowflakeType type,
        object? value,
        int? size = null,
        byte? precision = null,
        byte? scale = null,
        string? typeName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateType(type);
        ValidateBounds(size, precision, scale);

        Name = name;
        Type = type;
        Value = value;
        Size = size;
        Precision = precision;
        Scale = scale;
        if (typeName == null)
        {
            TypeName = TypeNameFor(type);
        }
        else
        {
            TypeName = typeName;
        }

        DbType = MapDbType(type);
    }

    /// <summary>ADO.NET DBType used for the parameter.</summary>
    public DbType DbType { get; }

    /// <summary>Parameter name including the provider prefix.</summary>
    public string Name { get; }

    /// <summary>Optional numeric precision.</summary>
    public byte? Precision { get; }

    /// <summary>Optional numeric scale.</summary>
    public byte? Scale { get; }

    /// <summary>Optional provider size.</summary>
    public int? Size { get; }

    /// <summary>Snowflake type.</summary>
    public SnowflakeType Type { get; }

    /// <summary>Provider-specific type name for VARIANT, ARRAY, OBJECT and timestamp types.</summary>
    public string? TypeName { get; }

    /// <summary>Value, or null when the parameter is DBNull.</summary>
    public object? Value { get; }

    /// <summary>Applies the parameter, its type and its optional metadata to an ADO.NET parameter.</summary>
    /// <param name="parameter">Target ADO.NET parameter.</param>
    public void ApplyTo(DbParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.ParameterName = Name;
        parameter.DbType = DbType;
        parameter.Value = Value == null ? DBNull.Value : Value;
        if (Size.HasValue)
        {
            parameter.Size = Size.Value;
        }

        if (Precision.HasValue)
        {
            parameter.Precision = Precision.Value;
        }

        if (Scale.HasValue)
        {
            parameter.Scale = Scale.Value;
        }

        if (TypeName == null)
        {
            return;
        }

        PropertyInfo? property = parameter.GetType().GetProperty(
            "TypeName",
            BindingFlags.Public | BindingFlags.Instance);
        if (property != null && property.CanWrite && property.PropertyType == typeof(string))
        {
            property.SetValue(parameter, TypeName);
        }
    }

    /// <summary>Creates a parameter from a CLR value, inferring its Snowflake type.</summary>
    /// <param name="name">Parameter name including the provider prefix.</param>
    /// <param name="value">Value; null requires an explicit type.</param>
    /// <param name="type">Optional explicit Snowflake type.</param>
    /// <param name="size">Optional provider size.</param>
    /// <param name="precision">Optional numeric precision; inferred for decimal.</param>
    /// <param name="scale">Optional numeric scale; inferred for decimal.</param>
    /// <returns>The typed parameter.</returns>
    /// <exception cref="ArgumentException">The name is empty or a null value has no explicit type.</exception>
    /// <exception cref="InvalidCastException">The value does not match the explicit type.</exception>
    /// <exception cref="NotSupportedException">The CLR type has no Snowflake mapping.</exception>
    public static SnowflakeParameter FromValue(
        string name,
        object? value,
        SnowflakeType? type = null,
        int? size = null,
        byte? precision = null,
        byte? scale = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (value == null && type == null)
        {
            throw new ArgumentException("A null value requires an explicit SnowflakeType.", nameof(value));
        }

        SnowflakeType resolvedType = ResolveType(value, type);
        ValidateCompatibility(value, resolvedType);
        (byte? resolvedPrecision, byte? resolvedScale) = ResolvePrecisionScale(value, resolvedType, precision, scale);
        ValidatePrecisionScale(resolvedPrecision, resolvedScale);

        string? typeName = TypeNameFor(resolvedType);
        return new SnowflakeParameter(name, resolvedType, value, size, resolvedPrecision, resolvedScale, typeName);
    }

    private static (byte Precision, byte Scale) DescribeDecimal(decimal value)
    {
        string text = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
        int dot = text.IndexOf('.');
        int digits = dot < 0 ? text.Length : text.Length - 1;
        int scale = dot < 0 ? 0 : text.Length - dot - 1;
        if (digits > 38 || scale > 38)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Decimal exceeds Snowflake NUMBER(38) precision or scale.");
        }

        return (digits == 0 ? (byte)1 : (byte)digits, (byte)scale);
    }

    private static SnowflakeType InferType(object value)
    {
        return value switch
        {
            string => SnowflakeType.Text,
            bool => SnowflakeType.Boolean,
            long or int or short or byte or sbyte or ushort or uint => SnowflakeType.Int64,
            decimal => SnowflakeType.Decimal,
            double or float => SnowflakeType.Double,
            DateTime => IsUtcDateTime(value)
                ? SnowflakeType.TimestampLtz
                : SnowflakeType.TimestampNtz,
            DateTimeOffset => SnowflakeType.TimestampTz,
            DateOnly => SnowflakeType.Date,
            byte[] => SnowflakeType.Binary,
            Guid => SnowflakeType.Text,
            _ => SnowflakeType.Unknown
        };
    }

    private static bool IsCompatible(object value, SnowflakeType type)
    {
        return type switch
        {
            SnowflakeType.Text => IsType(value, typeof(string), typeof(Guid)),
            SnowflakeType.Boolean => IsType(value, typeof(bool)),
            SnowflakeType.Int64 => IsType(
                value,
                typeof(long),
                typeof(int),
                typeof(short),
                typeof(byte),
                typeof(sbyte),
                typeof(ushort),
                typeof(uint)),
            SnowflakeType.Decimal => IsType(value, typeof(decimal)),
            SnowflakeType.Double => IsType(value, typeof(double), typeof(float)),
            SnowflakeType.Date => IsType(value, typeof(DateOnly)),
            SnowflakeType.TimestampNtz => IsType(value, typeof(DateTime)),
            SnowflakeType.TimestampLtz => IsType(value, typeof(DateTime)),
            SnowflakeType.TimestampTz => IsType(value, typeof(DateTimeOffset)),
            SnowflakeType.Variant or SnowflakeType.Array or SnowflakeType.Object => IsType(value, typeof(string)),
            SnowflakeType.Binary => IsType(value, typeof(byte[])),
            _ => false
        };
    }

    private static bool IsType(object value, params Type[] types)
    {
        return Array.IndexOf(types, value.GetType()) >= 0;
    }

    private static bool IsUtcDateTime(object value)
    {
        DateTime? dateTime = value as DateTime?;
        return dateTime.HasValue && dateTime.Value.Kind == DateTimeKind.Utc;
    }

    private static DbType MapDbType(SnowflakeType type)
    {
        return type switch
        {
            SnowflakeType.Text => DbType.String,
            SnowflakeType.Boolean => DbType.Boolean,
            SnowflakeType.Int64 => DbType.Int64,
            SnowflakeType.Decimal => DbType.Decimal,
            SnowflakeType.Double => DbType.Double,
            SnowflakeType.Date => DbType.Date,
            SnowflakeType.TimestampNtz => DbType.DateTime,
            SnowflakeType.TimestampLtz => DbType.DateTime,
            SnowflakeType.TimestampTz => DbType.DateTimeOffset,
            SnowflakeType.Variant => DbType.Object,
            SnowflakeType.Array => DbType.Object,
            SnowflakeType.Object => DbType.Object,
            SnowflakeType.Binary => DbType.Binary,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    private static (byte? Precision, byte? Scale) ResolvePrecisionScale(
        object? value,
        SnowflakeType type,
        byte? precision,
        byte? scale)
    {
        decimal? decimalValue = value as decimal?;
        if (precision == null && type == SnowflakeType.Decimal && decimalValue != null)
        {
            (byte resolvedPrecision, byte resolvedScale) = DescribeDecimal(decimalValue.Value);
            precision = resolvedPrecision;
            scale = resolvedScale;
        }

        return (precision, scale);
    }

    private static SnowflakeType ResolveType(object? value, SnowflakeType? type)
    {
        if (type != null)
        {
            return type.Value;
        }

        if (value == null)
        {
            throw new ArgumentException("A null value requires an explicit SnowflakeType.", nameof(value));
        }

        SnowflakeType inferred = InferType(value);
        if (inferred == SnowflakeType.Unknown)
        {
            throw new NotSupportedException("SnowflakeType.Unknown cannot be used for a parameter.");
        }

        return inferred;
    }

    private static string? TypeNameFor(SnowflakeType type)
    {
        return type switch
        {
            SnowflakeType.TimestampNtz => "TIMESTAMP_NTZ",
            SnowflakeType.TimestampLtz => "TIMESTAMP_LTZ",
            SnowflakeType.TimestampTz => "TIMESTAMP_TZ",
            SnowflakeType.Variant => "VARIANT",
            SnowflakeType.Array => "ARRAY",
            SnowflakeType.Object => "OBJECT",
            SnowflakeType.Binary => "BINARY",
            _ => null
        };
    }

    private static void ValidateBounds(int? size, byte? precision, byte? scale)
    {
        if (size.HasValue && size.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        if (precision.HasValue && precision.Value == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(precision));
        }

        if (scale.HasValue && precision.HasValue && scale.Value > precision.Value)
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        if (scale.HasValue && scale.Value > 38)
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }
    }

    private static void ValidateCompatibility(object? value, SnowflakeType type)
    {
        if (value == null)
        {
            return;
        }

        if (!IsCompatible(value, type))
        {
            throw new InvalidCastException(
                $"A {value.GetType().FullName} value cannot be bound as {type}.");
        }
    }

    private static void ValidatePrecisionScale(byte? precision, byte? scale)
    {
        if (precision == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(precision));
        }

        if (scale != null && precision != null && scale.Value > precision.Value)
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }
    }

    private static void ValidateType(SnowflakeType type)
    {
        if (type == SnowflakeType.Unknown)
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }
    }
}
// Jesus is King ✝️
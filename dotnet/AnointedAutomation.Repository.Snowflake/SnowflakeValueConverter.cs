// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Explicit conversion of scalar values to requested types.</summary>
public static class SnowflakeValueConverter
{
    /// <summary>Converts a reader value to <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="value">Reader value, possibly null or DBNull.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="InvalidOperationException">The value is null and T is non-nullable.</exception>
    /// <exception cref="InvalidCastException">The value cannot be converted to T.</exception>
    public static T Convert<T>(object? value)
    {
        Type target = typeof(T);
        DBNull? dbNull = value as DBNull;
        if (value == null || dbNull != null)
        {
            return ConvertNull<T>(target);
        }

        if (target.IsInstanceOfType(value))
        {
            return (T)value;
        }

        Type? underlying = Nullable.GetUnderlyingType(target);
        Type effective = underlying == null ? target : underlying;
        return ConvertTyped<T>(value, effective);
    }

    private static T ConvertNull<T>(Type target)
    {
        if (target == typeof(object) || !target.IsValueType)
        {
            return default!;
        }

        if (Nullable.GetUnderlyingType(target) != null)
        {
            return default!;
        }

        throw new InvalidOperationException("The scalar value is null but T is a non-nullable value type.");
    }

    private static object? ConvertSimple(object value, Type effective)
    {
        string? text = value as string;
        if (effective == typeof(Guid) && text != null)
        {
            return Guid.Parse(text, CultureInfo.InvariantCulture);
        }

        if (effective == typeof(string) && text != null)
        {
            return text;
        }

        if (effective == typeof(bool) && text != null)
        {
            return bool.Parse(text);
        }

        return null;
    }

    private static object? ConvertSpecial(object value, Type effective)
    {
        object? temporal = ConvertTemporal(value, effective);
        if (temporal != null)
        {
            return temporal;
        }

        return ConvertSimple(value, effective);
    }

    private static object? ConvertTemporal(object value, Type effective)
    {
        DateTimeOffset? dateTimeOffset = value as DateTimeOffset?;
        if (effective == typeof(DateTime) && dateTimeOffset != null)
        {
            return dateTimeOffset.Value.DateTime;
        }

        DateTime? dateTime = value as DateTime?;
        if (effective == typeof(DateTimeOffset) && dateTime != null)
        {
            return new DateTimeOffset(dateTime.Value);
        }

        return null;
    }

    private static T ConvertTyped<T>(object value, Type effective)
    {
        object? special = ConvertSpecial(value, effective);
        if (special != null)
        {
            return (T)special;
        }

        object converted = System.Convert.ChangeType(value, effective, CultureInfo.InvariantCulture);
        return (T)converted;
    }
}
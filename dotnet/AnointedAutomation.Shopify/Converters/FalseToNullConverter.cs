// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify.Converters;

/// <summary>
/// A custom boolean converter that converts False to null and null to False.
/// </summary>
public class FalseToNullConverter : JsonConverter
{
    /// <inheritdoc/>
    public override bool CanConvert(Type objectType)
    {
        return (objectType == typeof(string) || objectType == typeof(bool) || objectType == typeof(bool?));
    }

    /// <inheritdoc/>
    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        object? rawValue = reader.Value;
        if (rawValue == null)
            return false;

        string? text = rawValue.ToString();
        if (string.Equals(text, string.Empty, StringComparison.Ordinal))
            return false;

        if (bool.TryParse(text, out bool output))
            return output;

        throw new JsonReaderException("Unable to convert JSON value.");
    }

    /// <inheritdoc/>
    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();
            return;
        }

        if (!bool.TryParse(value.ToString(), out bool parsedBool))
            throw new JsonWriterException("Unable to convert JSON value.");

        if (parsedBool == false)
            writer.WriteNull();
        else
            writer.WriteValue(true);
    }
}

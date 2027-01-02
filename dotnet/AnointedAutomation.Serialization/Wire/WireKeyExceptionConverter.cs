// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Serialization.Wire
{

    /// <summary>Reads and writes the two stored fields of a <see cref="WireKeyException"/> without the exception members.</summary>
    internal sealed class WireKeyExceptionConverter : JsonConverter<WireKeyException>
    {
        /// <summary>Reads a stored key exception.</summary>
        public override WireKeyException Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("A stored wire key exception must be a JSON object.");
            }

            string? pointer = null;
            string? vendorKey = null;
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    if (pointer == null || vendorKey == null)
                    {
                        throw new JsonException("A stored wire key exception needs both Pointer and VendorKey.");
                    }

                    return new WireKeyException(pointer, vendorKey);
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    throw new JsonException("A stored wire key exception has a malformed property.");
                }

                string name = reader.GetString() ?? throw new JsonException("A stored wire key exception has a blank property name.");
                reader.Read();
                if (string.Equals(name, "Pointer", StringComparison.Ordinal))
                {
                    pointer = ReadString(ref reader);
                }
                else if (string.Equals(name, "VendorKey", StringComparison.Ordinal))
                {
                    vendorKey = ReadString(ref reader);
                }
                else
                {
                    throw new JsonException($"A stored wire key exception has the unknown property '{name}'.");
                }
            }

            throw new JsonException("A stored wire key exception is incomplete.");
        }

        /// <summary>Writes a stored key exception.</summary>
        public override void Write(Utf8JsonWriter writer, WireKeyException value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            ArgumentNullException.ThrowIfNull(value);
            writer.WriteStartObject();
            writer.WriteString("Pointer", value.Pointer);
            writer.WriteString("VendorKey", value.VendorKey);
            writer.WriteEndObject();
        }

        private static string ReadString(ref Utf8JsonReader reader)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("A stored wire key exception field must be a string.");
            }

            return reader.GetString() ?? throw new JsonException("A stored wire key exception field must not be null.");
        }
    }
}

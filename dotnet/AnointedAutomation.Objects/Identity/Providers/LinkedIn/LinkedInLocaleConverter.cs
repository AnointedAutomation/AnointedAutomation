// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnointedAutomation.Objects.LinkedIn
{

    /// <summary>
    /// Reads a LinkedIn <c>locale</c> given either as an object (<c>{"country","language"}</c>) or as a string
    /// (<c>"en-US"</c> or <c>"en_US"</c>: language before the separator, country after); writes the object form.
    /// </summary>
    public class LinkedInLocaleConverter : JsonConverter
    {
        /// <inheritdoc />
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(LinkedInLocale);
        }

        /// <summary>Splits <c>"en-US"</c> / <c>"en_US"</c> into language and country; empty gives null.</summary>
        public static LinkedInLocale? Parse(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            string[] parts = value.Split(new[] { '-', '_' }, System.StringSplitOptions.None);
            return new LinkedInLocale
            {
                Language = parts[0],
                Country = parts.Length > 1 ? parts[1] : null
            };
        }

        /// <inheritdoc />
        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            if (reader.TokenType == JsonToken.String)
            {
                return Parse((string?)reader.Value);
            }

            JObject obj = JObject.Load(reader);
            return new LinkedInLocale
            {
                Country = (string?)obj["country"],
                Language = (string?)obj["language"]
            };
        }

        /// <inheritdoc />
        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            LinkedInLocale? locale = (LinkedInLocale?)value;
            if (locale == null)
            {
                writer.WriteNull();
                return;
            }

            writer.WriteStartObject();
            writer.WritePropertyName("country");
            writer.WriteValue(locale.Country);
            writer.WritePropertyName("language");
            writer.WriteValue(locale.Language);
            writer.WriteEndObject();
        }
    }
}

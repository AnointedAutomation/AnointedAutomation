// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>JSON serialization for manifests, state and ready markers.</summary>
    internal static class FileExchangeJson
    {
        /// <summary>Gets the shared serializer options: indented, PascalCase names and all properties included.</summary>
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };

        /// <summary>Serializes a value to indented JSON.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="value">The value.</param>
        /// <returns>The JSON text.</returns>
        public static string Serialize<T>(T value)
        {
            return System.Text.Json.JsonSerializer.Serialize(value, Options);
        }

        /// <summary>Deserializes JSON or throws a clear manifest/state error.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="json">The JSON text.</param>
        /// <param name="context">The context used in the error message.</param>
        /// <returns>The deserialized value.</returns>
        /// <exception cref="FileExchangeException">Thrown when the JSON is invalid or the value is null.</exception>
        public static T Deserialize<T>(string json, string context)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FileExchangeException(FileExchangeErrors.ManifestInvalid, context + " is empty.");
            }

            T? value;
            try
            {
                value = System.Text.Json.JsonSerializer.Deserialize<T>(json, Options);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new FileExchangeException(FileExchangeErrors.ManifestInvalid, context + " is not valid JSON: " + ex.Message, ex);
            }

            if (value == null)
            {
                throw new FileExchangeException(FileExchangeErrors.ManifestInvalid, context + " was null.");
            }

            return value;
        }
    }
}
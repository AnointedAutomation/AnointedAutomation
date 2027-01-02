// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Text.Json;

namespace AnointedAutomation.ETL
{
    /// <summary>Shared JSON reading helpers used by <see cref="RunManifest"/> and <see cref="VerificationManifest"/>.</summary>
    internal static class ManifestJsonReader
    {
        internal static string GetString(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return string.Empty; }
            string? s = value.GetString();
            return s == null ? string.Empty : s;
        }

        internal static string? GetNullableString(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
            return value.GetString();
        }

        internal static int GetInt(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return 0; }
            return value.GetInt32();
        }

        internal static int? GetNullableInt(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
            return value.GetInt32();
        }

        internal static bool GetBool(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return false; }
            return value.GetBoolean();
        }

        internal static DateTimeOffset GetDateTime(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return default; }
            return DateTimeOffset.Parse(value.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        internal static DateTimeOffset? GetNullableDateTime(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
            return DateTimeOffset.Parse(value.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        internal static JsonElement GetObject(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("The manifest is missing the '" + name + "' object.");
            }
            return value;
        }

        internal static JsonElement GetArray(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("The manifest is missing the '" + name + "' array.");
            }
            return value;
        }

        internal static T GetEnum<T>(JsonElement obj, string name) where T : struct, Enum
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return default; }
            if (value.TryGetInt32(out int i)) { return (T)Enum.ToObject(typeof(T), i); }
            return default;
        }
    }
}

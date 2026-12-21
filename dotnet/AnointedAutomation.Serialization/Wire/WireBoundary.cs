// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using AnointedAutomation.Serialization.SystemTextJson;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// The ONE place outside JSON enters and leaves: <see cref="Inbound(WireProfile, ReadOnlySpan{byte})"/> rewrites every
    /// key to Anointed casing and records the vendor's wire pattern in a <see cref="WireStamp"/>;
    /// <see cref="Outbound"/> restores the vendor's exact keys. Typed DTOs go through
    /// <see cref="Deserialize{T}"/> / <see cref="Serialize{T}"/> / <see cref="OptionsFor"/>. Nothing here matches keys
    /// case-insensitively, and nothing here logs: callers log.
    /// </summary>
    public static class WireBoundary
    {
        private const string ArrayElement = "[]";
        private const string Escape = "~";

        private static readonly Regex DateString = new Regex(
            @"^[0-9]{4}-[0-9]{2}-[0-9]{2}(T[0-9]{2}:[0-9]{2}(:[0-9]{2}(\.[0-9]{1,9})?)?(Z|[+-][0-9]{2}:[0-9]{2})?)?\z",
            RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        private static readonly ConcurrentDictionary<string, JsonSerializerOptions> OptionsByProfile =
            new ConcurrentDictionary<string, JsonSerializerOptions>(StringComparer.Ordinal);

        /// <summary>
        /// Deserializes a typed vendor DTO: each member's wire name is the profile's rendering of the member name,
        /// matched case-sensitively.
        /// </summary>
        /// <exception cref="JsonException">The JSON is invalid or deserializes to null.</exception>
        public static T Deserialize<T>(WireProfile profile, ReadOnlySpan<byte> utf8Json)
        {
            ArgumentNullException.ThrowIfNull(profile);
            T? value = JsonSerializer.Deserialize<T>(utf8Json, OptionsFor(profile));
            if (ReferenceEquals(value, null))
            {
                throw new JsonException($"WireBoundary.Deserialize<{typeof(T).Name}>({profile.Name}): the document deserialized to null.");
            }

            return value;
        }

        /// <summary>
        /// Rewrites every key of the vendor JSON in <paramref name="utf8Json"/> to Anointed casing. Never throws on valid
        /// JSON (collisions are escaped, unknown irregular keys recorded) except a bare <c>null</c> document, which has no
        /// keys to map and throws <see cref="JsonException"/>. Invalid JSON throws <see cref="JsonException"/>.
        /// </summary>
        public static WireResult Inbound(WireProfile profile, ReadOnlySpan<byte> utf8Json)
        {
            ArgumentNullException.ThrowIfNull(profile);
            JsonNode? root = JsonNode.Parse(utf8Json);
            if (root == null)
            {
                throw new JsonException($"WireBoundary.Inbound({profile.Name}): the document is a bare null, not an object, array or value.");
            }

            return Inbound(profile, root);
        }

        /// <summary>
        /// Same as the byte overload for an already parsed tree. The input node is not mutated; a new tree is returned
        /// with the key order preserved.
        /// </summary>
        public static WireResult Inbound(WireProfile profile, JsonNode vendorJson)
        {
            ArgumentNullException.ThrowIfNull(profile);
            ArgumentNullException.ThrowIfNull(vendorJson);
            List<WireKeyException> exceptions = new List<WireKeyException>();
            List<string> vendorPath = new List<string>();
            JsonNode data = InboundNode(profile, vendorJson, vendorPath, string.Empty, exceptions);
            return new WireResult(data, new WireStamp(profile.Name, exceptions));
        }

        /// <summary>
        /// The serializer options for typed DTOs of <paramref name="profile"/>: case-sensitive, member names rendered by the
        /// profile, UTC DateTime converter, no enum converter. One cached instance per profile name. Using a type whose member
        /// has [JsonPropertyName], or whose members collide on one vendor key, throws <see cref="InvalidOperationException"/>
        /// when the options first meet that type.
        /// </summary>
        public static JsonSerializerOptions OptionsFor(WireProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);
            return OptionsByProfile.GetOrAdd(profile.Name, _ => CreateOptions(profile));
        }

        /// <summary>
        /// Restores the vendor's exact keys in <paramref name="ours"/> using <paramref name="stamp"/>. The input is not mutated.
        /// </summary>
        /// <exception cref="InvalidOperationException"><paramref name="stamp"/> belongs to another profile.</exception>
        public static JsonNode Outbound(WireProfile profile, JsonNode ours, WireStamp stamp)
        {
            ArgumentNullException.ThrowIfNull(profile);
            ArgumentNullException.ThrowIfNull(ours);
            ArgumentNullException.ThrowIfNull(stamp);
            if (!string.Equals(stamp.Profile, profile.Name, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"The stamp belongs to profile '{stamp.Profile}', not '{profile.Name}'.");
            }

            Dictionary<string, string> recorded = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (WireKeyException exception in stamp.Exceptions)
            {
                recorded[exception.Pointer] = exception.VendorKey;
            }

            List<string> vendorPath = new List<string>();
            return OutboundNode(profile, ours, vendorPath, string.Empty, recorded);
        }

        /// <summary>Serializes a typed vendor DTO with the vendor's key style.</summary>
        public static string Serialize<T>(WireProfile profile, T value)
        {
            ArgumentNullException.ThrowIfNull(profile);
            return JsonSerializer.Serialize(value, OptionsFor(profile));
        }

        private static void ApplyProfile(WireProfile profile, JsonTypeInfo typeInfo)
        {
            if (typeInfo.Kind != JsonTypeInfoKind.Object)
            {
                return;
            }

            Dictionary<string, string> memberByWireName = new Dictionary<string, string>(StringComparer.Ordinal);
            List<KeyValuePair<JsonPropertyInfo, string>> renames = new List<KeyValuePair<JsonPropertyInfo, string>>();
            foreach (JsonPropertyInfo property in typeInfo.Properties)
            {
                MemberInfo? member = property.AttributeProvider as MemberInfo;
                string memberName = property.Name;
                if (member != null)
                {
                    memberName = member.Name;
                }

                if (HasExplicitName(property))
                {
                    throw new InvalidOperationException($"{typeInfo.Type.Name}.{memberName} has [JsonPropertyName]; wire DTOs take their names from the WireProfile");
                }

                string wireName = WireKeyMapper.ToVendor(property.Name, profile);
                string? other;
                if (memberByWireName.TryGetValue(wireName, out other))
                {
                    throw new InvalidOperationException($"{typeInfo.Type.Name}.{memberName} and {typeInfo.Type.Name}.{other} both map to the wire key '{wireName}' in profile '{profile.Name}'");
                }

                memberByWireName.Add(wireName, memberName);
                renames.Add(new KeyValuePair<JsonPropertyInfo, string>(property, wireName));
            }

            foreach (KeyValuePair<JsonPropertyInfo, string> rename in renames)
            {
                rename.Key.Name = rename.Value;
            }
        }

        private static bool Collides(JsonObject result, string ours)
        {
            char first = ours[0];
            char swapped = char.IsUpper(first) ? char.ToLowerInvariant(first) : char.ToUpperInvariant(first);
            return result.ContainsKey(ours) || result.ContainsKey(swapped + ours.Substring(1));
        }

        private static JsonSerializerOptions CreateOptions(WireProfile profile)
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = false,
                PropertyNamingPolicy = null,
                DictionaryKeyPolicy = null,
            };
            options.Converters.Add(new UtcDateTimeJsonConverter());
            DefaultJsonTypeInfoResolver resolver = new DefaultJsonTypeInfoResolver();
            resolver.Modifiers.Add(typeInfo => ApplyProfile(profile, typeInfo));
            options.TypeInfoResolver = resolver;
            return options;
        }

        private static string EscapePointer(string key) =>
            key.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

        private static bool HasExplicitName(JsonPropertyInfo property)
        {
            ICustomAttributeProvider? provider = property.AttributeProvider;
            return provider != null
                && provider.GetCustomAttributes(typeof(JsonPropertyNameAttribute), inherit: true).Length > 0;
        }

        private static JsonNode InboundNode(WireProfile profile, JsonNode node, List<string> vendorPath, string pointer, List<WireKeyException> exceptions)
        {
            JsonObject? obj = node as JsonObject;
            if (obj != null)
            {
                return InboundObject(profile, obj, vendorPath, pointer, exceptions);
            }

            JsonArray? array = node as JsonArray;
            if (array != null)
            {
                JsonArray copy = new JsonArray();
                for (int i = 0; i < array.Count; i++)
                {
                    JsonNode? element = array[i];
                    if (element == null)
                    {
                        copy.Add(null);
                        continue;
                    }

                    vendorPath.Add(ArrayElement);
                    copy.Add(InboundNode(profile, element, vendorPath, pointer + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), exceptions));
                    vendorPath.RemoveAt(vendorPath.Count - 1);
                }

                return copy;
            }

            return node.DeepClone();
        }

        private static JsonObject InboundObject(WireProfile profile, JsonObject source, List<string> vendorPath, string pointer, List<WireKeyException> exceptions)
        {
            bool opaque = profile.IsOpaqueObject(vendorPath);
            JsonObject result = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> property in source)
            {
                string vendorKey = property.Key;
                JsonNode? value = property.Value;
                string ourKey = MapInboundKey(profile, vendorKey, KindOf(value), opaque, result, pointer, exceptions);

                JsonNode? child = null;
                if (value != null)
                {
                    vendorPath.Add(vendorKey);
                    child = InboundNode(profile, value, vendorPath, pointer + "/" + EscapePointer(ourKey), exceptions);
                    vendorPath.RemoveAt(vendorPath.Count - 1);
                }

                result.Add(ourKey, child);
            }

            return result;
        }

        private static WireValueKind KindOf(JsonNode? node)
        {
            if (node == null)
            {
                return WireValueKind.Reference;
            }

            switch (node.GetValueKind())
            {
                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return WireValueKind.Value;
                case JsonValueKind.String:
                    // The pattern spans yyyy-MM-dd through yyyy-MM-ddTHH:mm:ss.fffffffff+HH:mm.
                    string text = node.GetValue<string>();
                    if (text.Length >= 10 && text.Length <= 35 && DateString.IsMatch(text))
                    {
                        return WireValueKind.Value;
                    }

                    return WireValueKind.Reference;
                default:
                    return WireValueKind.Reference;
            }
        }

        private static string MapInboundKey(
            WireProfile profile,
            string vendorKey,
            WireValueKind kind,
            bool opaque,
            JsonObject result,
            string pointer,
            List<WireKeyException> exceptions)
        {
            if (vendorKey.StartsWith('~') || vendorKey.StartsWith('$'))
            {
                return Escape + vendorKey;
            }

            if (opaque || WireKeyMapper.IsAutoOpaque(vendorKey))
            {
                return vendorKey;
            }

            string ours = WireKeyMapper.ToOurs(vendorKey, kind);
            if (WireKeyMapper.IsAutoOpaque(ours) || Collides(result, ours))
            {
                return Escape + vendorKey;
            }

            if (!string.Equals(WireKeyMapper.ToVendor(ours, profile), vendorKey, StringComparison.Ordinal))
            {
                exceptions.Add(new WireKeyException(pointer + "/" + EscapePointer(ours), vendorKey));
            }

            return ours;
        }

        private static JsonNode OutboundNode(WireProfile profile, JsonNode node, List<string> vendorPath, string pointer, Dictionary<string, string> recorded)
        {
            JsonObject? obj = node as JsonObject;
            if (obj != null)
            {
                return OutboundObject(profile, obj, vendorPath, pointer, recorded);
            }

            JsonArray? array = node as JsonArray;
            if (array != null)
            {
                JsonArray copy = new JsonArray();
                for (int i = 0; i < array.Count; i++)
                {
                    JsonNode? element = array[i];
                    if (element == null)
                    {
                        copy.Add(null);
                        continue;
                    }

                    vendorPath.Add(ArrayElement);
                    copy.Add(OutboundNode(profile, element, vendorPath, pointer + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), recorded));
                    vendorPath.RemoveAt(vendorPath.Count - 1);
                }

                return copy;
            }

            return node.DeepClone();
        }

        private static JsonObject OutboundObject(WireProfile profile, JsonObject source, List<string> vendorPath, string pointer, Dictionary<string, string> recorded)
        {
            bool opaque = profile.IsOpaqueObject(vendorPath);
            JsonObject result = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> property in source)
            {
                string ourKey = property.Key;
                JsonNode? value = property.Value;
                string childPointer = pointer + "/" + EscapePointer(ourKey);
                string vendorKey;
                string? recordedKey;
                if (ourKey.StartsWith('~'))
                {
                    vendorKey = ourKey.Substring(1);
                }
                else if (opaque || WireKeyMapper.IsAutoOpaque(ourKey))
                {
                    vendorKey = ourKey;
                }
                else if (recorded.TryGetValue(childPointer, out recordedKey))
                {
                    vendorKey = recordedKey;
                }
                else
                {
                    vendorKey = WireKeyMapper.ToVendor(ourKey, profile);
                }

                JsonNode? child = null;
                if (value != null)
                {
                    vendorPath.Add(vendorKey);
                    child = OutboundNode(profile, value, vendorPath, childPointer, recorded);
                    vendorPath.RemoveAt(vendorPath.Count - 1);
                }

                result.Add(vendorKey, child);
            }

            return result;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Computes canonical checksums over JSON rows.
    /// <para>The canonical form sorts object properties and ignores whitespace, so equivalent rows
    /// serialized with different property order or formatting produce the same checksum. The
    /// algorithm is SHA-256 over the canonical UTF-8 bytes.</para></summary>
    public static class CanonicalChecksum
    {
        /// <summary>The canonical checksum algorithm.</summary>
        public const string Algorithm = "SHA-256";

        /// <summary>Computes the canonical checksum of one JSON object.
        /// <para>Equivalent objects with different property order or whitespace produce the same value.</para></summary>
        /// <param name="row">The row to checksum.</param>
        /// <returns>The lowercase hex SHA-256 digest.</returns>
        public static string Compute(JsonObject row)
        {
            if (row == null) { throw new ArgumentNullException(nameof(row)); }
            StringBuilder sb = new StringBuilder();
            AppendCanonical(sb, row);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }

        /// <summary>Computes the canonical checksum of a row set.
        /// <para>The digest covers the concatenation of each row's canonical digest in stable order,
        /// so adding, removing, or reordering rows changes the result, while re-serializing the same
        /// rows does not.</para></summary>
        /// <param name="rows">The rows to checksum.</param>
        /// <returns>The lowercase hex SHA-256 digest.</returns>
        public static string Compute(IEnumerable<JsonObject> rows)
        {
            if (rows == null) { throw new ArgumentNullException(nameof(rows)); }
            StringBuilder sb = new StringBuilder();
            foreach (JsonObject row in rows)
            {
                if (row == null) { throw new ArgumentException("The row set contains a null row.", nameof(rows)); }
                if (sb.Length > 0) { sb.Append('|'); }
                sb.Append(Compute(row));
            }
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }

        /// <summary>Computes the canonical checksum of a manifest's stable fields for audit linkage.</summary>
        public static string ComputeManifest(RunManifest manifest)
        {
            if (manifest == null) { throw new ArgumentNullException(nameof(manifest)); }
            return manifest.ComputeManifestHash();
        }

        private static void AppendCanonical(StringBuilder sb, JsonNode? node)
        {
            switch (node)
            {
                case JsonObject obj:
                    sb.Append('{');
                    bool first = true;
                    foreach (KeyValuePair<string, JsonNode?> property in obj.OrderBy(p => p.Key, StringComparer.Ordinal))
                    {
                        if (!first) { sb.Append(','); }
                        first = false;
                        sb.Append(JsonSerializer.Serialize(property.Key));
                        sb.Append(':');
                        AppendCanonical(sb, property.Value);
                    }
                    sb.Append('}');
                    break;
                case JsonArray arr:
                    sb.Append('[');
                    for (int i = 0; i < arr.Count; i++)
                    {
                        if (i > 0) { sb.Append(','); }
                        AppendCanonical(sb, arr[i]);
                    }
                    sb.Append(']');
                    break;
                case JsonValue _:
                    sb.Append(node.ToJsonString());
                    break;
                default:
                    sb.Append("null");
                    break;
            }
        }
    }
}

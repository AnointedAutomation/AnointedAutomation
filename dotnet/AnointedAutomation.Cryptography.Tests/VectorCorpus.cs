// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Reads the frozen files from Vectors/Wycheproof. See the adjacent NOTICE.md for provenance
    /// and <see cref="VectorCoverageTests"/> for the manifest checks.
    /// </summary>
    internal static class VectorCorpus
    {
        /// <summary>Folder holding every vector file, next to the test assembly.</summary>
        internal static string Root
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Vectors"); }
        }

        /// <summary>Decodes a hex field of a vector file.</summary>
        /// <param name="value">Hex text.</param>
        /// <returns>The decoded bytes.</returns>
        internal static byte[] Hex(string value)
        {
            return CryptoBytes.FromHex(value);
        }

        /// <summary>Opens one vector file.</summary>
        /// <param name="relativePath">Path below the vectors folder, for example <c>Wycheproof/x25519_test.json</c>.</param>
        /// <returns>The parsed document, which the caller disposes.</returns>
        internal static JsonDocument Load(string relativePath)
        {
            string path = Path.Combine(Root, relativePath);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The vector file is missing from the test output.", path);
            }

            return JsonDocument.Parse(File.ReadAllText(path));
        }

        /// <summary>Reads an optional hex field, returning an empty array when the field is absent.</summary>
        /// <param name="element">Object holding the field.</param>
        /// <param name="name">Field name.</param>
        /// <returns>The decoded bytes, or an empty array.</returns>
        internal static byte[] OptionalHex(JsonElement element, string name)
        {
            if (!element.TryGetProperty(name, out JsonElement field) || field.ValueKind == JsonValueKind.Null)
            {
                return Array.Empty<byte>();
            }

            return Hex(field.GetString() ?? throw new JsonException("Missing vector field."));
        }
    }
}

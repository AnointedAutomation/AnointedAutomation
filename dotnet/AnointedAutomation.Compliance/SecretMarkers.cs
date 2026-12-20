// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The safe-call markers as they are stored in <c>Resources/secret-safe-calls.json</c>.
    /// </summary>
    internal sealed class SecretSafeCallSet
    {
        /// <summary>
        /// What the markers are for, written for a person reading the data file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The calls that hash, fingerprint, mask or otherwise remove the value of their argument.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("safe-calls")]
        public List<string> SafeCalls { get; set; } = new List<string>();

        /// <summary>
        /// The version of the marker data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
    }

    /// <summary>
    /// The calls the audit treats as safe for a secret argument, loaded at runtime from the embedded data file
    /// <c>Resources/secret-safe-calls.json</c>. A secret wrapped in one of these calls is hashed, fingerprinted or
    /// masked, so its value never reaches the log. The names are data, never a list in C# code, so a new helper can be
    /// recognised without a source change.
    /// </summary>
    internal static class SecretMarkers
    {
        /// <summary>
        /// The file name of the embedded marker data.
        /// </summary>
        private const string ResourceSuffix = "secret-safe-calls.json";

        /// <summary>
        /// The marker data, read once on first use.
        /// </summary>
        private static readonly Lazy<SecretSafeCallSet> LoadedMarkers = new Lazy<SecretSafeCallSet>(Load);

        /// <summary>
        /// What the marker data says it is for.
        /// </summary>
        public static string Description => LoadedMarkers.Value.Description;

        /// <summary>
        /// The calls that remove the value of their argument.
        /// </summary>
        public static IReadOnlyList<string> SafeCalls => LoadedMarkers.Value.SafeCalls;

        /// <summary>
        /// Tells whether the named call hashes, fingerprints or masks its argument, so a secret passed to it never reaches
        /// the log. The name is the one before the parenthesis, without its receiver, so <c>Hash(secret)</c> is safe while
        /// <c>secret</c> on its own is not.
        /// </summary>
        /// <param name="name">The called name, without its receiver.</param>
        /// <returns>True when the call removes the value of its argument.</returns>
        public static bool IsSafeCallName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string trimmed = name.Trim();
            foreach (string marker in SafeCalls)
            {
                if (string.Equals(trimmed, marker.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads the embedded marker data.
        /// </summary>
        /// <returns>The markers.</returns>
        /// <exception cref="InvalidOperationException">The embedded data is missing, unreadable or empty.</exception>
        private static SecretSafeCallSet Load()
        {
            Assembly assembly = typeof(SecretMarkers).Assembly;
            string? resourceName = null;
            foreach (string candidate in assembly.GetManifestResourceNames())
            {
                if (candidate.EndsWith(ResourceSuffix, StringComparison.Ordinal))
                {
                    resourceName = candidate;
                    break;
                }
            }

            if (resourceName == null)
            {
                throw new InvalidOperationException(
                    "The embedded safe call marker data '" + ResourceSuffix + "' is missing from " + assembly.GetName().Name + ".");
            }

            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("The embedded safe call marker data '" + resourceName + "' could not be opened.");
            }

            using StreamReader reader = new StreamReader(stream);
            SecretSafeCallSet? markers = JsonSerializer.Deserialize<SecretSafeCallSet>(reader.ReadToEnd());
            if (markers == null)
            {
                throw new InvalidOperationException("The embedded safe call marker data '" + resourceName + "' holds no markers.");
            }

            return markers;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One locally known vulnerable dependency range, as stored in <c>Resources/dependency-advisories.json</c>.
    /// </summary>
    internal sealed class DependencyAdvisory
    {
        /// <summary>
        /// The first fixed version: every version below it is affected.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("below")]
        public string Below { get; set; } = string.Empty;

        /// <summary>
        /// The advisory id, for example a CVE number.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The package the advisory applies to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("package")]
        public string Package { get; set; } = string.Empty;

        /// <summary>
        /// How serious an affected dependency is.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;

        /// <summary>
        /// What the advisory is, in one sentence.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }

    /// <summary>
    /// The advisory data as it is stored in <c>Resources/dependency-advisories.json</c>.
    /// </summary>
    internal sealed class DependencyAdvisorySet
    {
        /// <summary>
        /// The advisory ranges.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("advisories")]
        public List<DependencyAdvisory> Advisories { get; set; } = new List<DependencyAdvisory>();

        /// <summary>
        /// What the data is for, written for a person reading the file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The version of the advisory data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
    }

    /// <summary>
    /// The dependency advisories the audit compares manifests against, loaded at runtime from the embedded data file
    /// <c>Resources/dependency-advisories.json</c>. The list is data, never a list in C# code, so it can be refreshed
    /// without a code change and the audit stays local.
    /// </summary>
    internal static class DependencyAdvisories
    {
        /// <summary>
        /// The file name of the embedded advisory data.
        /// </summary>
        private const string ResourceSuffix = "dependency-advisories.json";

        /// <summary>
        /// The advisory data, read once on first use.
        /// </summary>
        private static readonly Lazy<DependencyAdvisorySet> LoadedAdvisories = new Lazy<DependencyAdvisorySet>(Load);

        /// <summary>
        /// The advisory ranges.
        /// </summary>
        public static IReadOnlyList<DependencyAdvisory> All => LoadedAdvisories.Value.Advisories;

        /// <summary>
        /// Reads the embedded advisory data.
        /// </summary>
        /// <returns>The advisories.</returns>
        /// <exception cref="InvalidOperationException">The embedded data is missing, unreadable or empty.</exception>
        private static DependencyAdvisorySet Load()
        {
            Assembly assembly = typeof(DependencyAdvisories).Assembly;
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
                    "The embedded dependency advisory data '" + ResourceSuffix + "' is missing from " + assembly.GetName().Name + ".");
            }

            using System.IO.Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("The embedded dependency advisory data '" + resourceName + "' could not be opened.");
            }

            using System.IO.StreamReader reader = new System.IO.StreamReader(stream);
            DependencyAdvisorySet? advisories = JsonSerializer.Deserialize<DependencyAdvisorySet>(reader.ReadToEnd());
            if (advisories == null)
            {
                throw new InvalidOperationException("The embedded dependency advisory data '" + resourceName + "' holds no advisories.");
            }

            return advisories;
        }
    }
}

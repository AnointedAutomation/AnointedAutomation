// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Compliance
{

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
            string? resourceName = assembly.GetManifestResourceNames().FirstOrDefault(candidate => candidate.EndsWith(ResourceSuffix, StringComparison.Ordinal));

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

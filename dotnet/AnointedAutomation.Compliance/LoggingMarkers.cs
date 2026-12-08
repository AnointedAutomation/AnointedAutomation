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
    /// The logging markers as they are stored in <c>Resources/logging-markers.json</c>.
    /// </summary>
    internal sealed class LoggingMarkerSet
    {
        /// <summary>
        /// The version of the marker data.
        /// </summary>
        [JsonPropertyName("version")]
        public int Version { get; set; }

        /// <summary>
        /// What the markers are for, written for a person reading the data file.
        /// </summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The qualifiers a log call goes through, including the logging-library and abstraction names.
        /// </summary>
        [JsonPropertyName("log-prefixes")]
        public List<string> LogPrefixes { get; set; } = new List<string>();

        /// <summary>
        /// The methods that write a log line.
        /// </summary>
        [JsonPropertyName("log-methods")]
        public List<string> LogMethods { get; set; } = new List<string>();
    }

    /// <summary>
    /// The markers the audit uses to recognise a log call, loaded at runtime from the embedded data file
    /// <c>Resources/logging-markers.json</c>. The markers are data, never a list in C# code, so a logging-library name
    /// can be detected without being written into a source file.
    /// </summary>
    internal static class LoggingMarkers
    {
        /// <summary>
        /// The file name of the embedded marker data.
        /// </summary>
        private const string ResourceSuffix = "logging-markers.json";

        /// <summary>
        /// The marker data, read once on first use.
        /// </summary>
        private static readonly Lazy<LoggingMarkerSet> LoadedMarkers = new Lazy<LoggingMarkerSet>(Load);

        /// <summary>
        /// The qualifiers a log call goes through.
        /// </summary>
        public static IReadOnlyList<string> LogPrefixes => LoadedMarkers.Value.LogPrefixes;

        /// <summary>
        /// The methods that write a log line.
        /// </summary>
        public static IReadOnlyList<string> LogMethods => LoadedMarkers.Value.LogMethods;

        /// <summary>
        /// What the marker data says it is for.
        /// </summary>
        public static string Description => LoadedMarkers.Value.Description;

        /// <summary>
        /// Reads the embedded marker data.
        /// </summary>
        /// <returns>The markers.</returns>
        /// <exception cref="InvalidOperationException">The embedded data is missing, unreadable or empty.</exception>
        private static LoggingMarkerSet Load()
        {
            Assembly assembly = typeof(LoggingMarkers).Assembly;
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
                    "The embedded logging marker data '" + ResourceSuffix + "' is missing from " + assembly.GetName().Name + ".");
            }

            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("The embedded logging marker data '" + resourceName + "' could not be opened.");
            }

            using StreamReader reader = new StreamReader(stream);
            LoggingMarkerSet? markers = JsonSerializer.Deserialize<LoggingMarkerSet>(reader.ReadToEnd());
            if (markers == null)
            {
                throw new InvalidOperationException("The embedded logging marker data '" + resourceName + "' holds no markers.");
            }

            return markers;
        }
    }
}

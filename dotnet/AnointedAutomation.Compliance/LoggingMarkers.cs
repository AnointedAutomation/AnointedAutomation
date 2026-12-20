// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The logging markers as they are stored in <c>Resources/logging-markers.json</c>.
    /// </summary>
    internal sealed class LoggingMarkerSet
    {
        /// <summary>
        /// What the markers are for, written for a person reading the data file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The methods that write a log line.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [JsonPropertyName("log-methods")]
        public List<string> LogMethods { get; set; } = new List<string>();

        /// <summary>
        /// The qualifiers a log call goes through, including the logging-library and abstraction names.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("log-prefixes")]
        public List<string> LogPrefixes { get; set; } = new List<string>();

        /// <summary>
        /// The version of the marker data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("version")]
        public int Version { get; set; }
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
        /// The log call matcher, built once on first use.
        /// </summary>
        private static readonly Lazy<Regex> LoadedLogCallPattern = new Lazy<Regex>(BuildLogCallPattern);

        /// <summary>
        /// The marker data, read once on first use.
        /// </summary>
        private static readonly Lazy<LoggingMarkerSet> LoadedMarkers = new Lazy<LoggingMarkerSet>(Load);

        /// <summary>
        /// Matches a call to a project log helper, whose name starts with or carries <c>Log</c> as a word segment:
        /// <c>LogTickFailure(</c>, <c>OutcomeLog.LogFailure(</c>. A lower-case <c>logFailure(</c> counts too, for the camel-case helpers of JavaScript. A wrapper that writes the exception through the logging
        /// library is a log call even when its own name says nothing the prefix list knows, so a catch that hands it the
        /// exception is recorded. The <c>Log</c> segment may not run into a lower-case letter, so a name that only starts
        /// with those letters, such as Login, Logout or Blog, is no log helper and a catch that redirects to sign-in does
        /// not pass on it. Two more shapes are log helpers: a camel-case helper whose name starts with a lower-case
        /// <c>log</c> followed by an upper-case letter (<c>logWarning(</c>, <c>logAndFail(</c>, <c>x.logFailure(</c>, never
        /// <c>login(</c> or <c>catalog(</c>), and a bare log callable named <c>log</c> or <c>logger</c> that is not a member
        /// of another object (<c>logger("error", ...)</c>, <c>this.#logger(</c>, never <c>Math.log(</c>).
        /// </summary>
        public static readonly Regex LogHelperCallPattern = new Regex(
            @"(?<![A-Za-z0-9_])(?:(?:[A-Za-z0-9_]*[a-z0-9_])?Log(?![a-z])|log(?=[A-Z_]))[A-Za-z0-9_]*\s*\(|(?<![A-Za-z0-9_$.])log(?:ger)?\s*\(",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// What the marker data says it is for.
        /// </summary>
        public static string Description => LoadedMarkers.Value.Description;

        /// <summary>
        /// Matches a log call such as <c>logger.LogError(</c> or <c>console.error(</c>, built from the marker data. Every
        /// auditor that asks "does this code write a log line" uses this one matcher.
        /// </summary>
        public static Regex LogCallPattern => LoadedLogCallPattern.Value;

        /// <summary>
        /// The methods that write a log line.
        /// </summary>
        public static IReadOnlyList<string> LogMethods => LoadedMarkers.Value.LogMethods;

        /// <summary>
        /// The qualifiers a log call goes through.
        /// </summary>
        public static IReadOnlyList<string> LogPrefixes => LoadedMarkers.Value.LogPrefixes;

        /// <summary>
        /// Tells whether the name that a line calls is a log call, so a name that only starts with a log word, such as
        /// <c>PrintableWebhookState</c> or <c>PrinterSignature.Verify</c>, is not taken for one. The name is the one
        /// before the parenthesis, never a prefix of it.
        /// </summary>
        /// <param name="name">The name of the call, without its receiver.</param>
        /// <returns>True when the call writes a log line.</returns>
        public static bool IsLogCallName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string lowered = name.Trim().ToLowerInvariant();
            foreach (string prefix in LogPrefixes)
            {
                if (string.Equals(lowered, prefix.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            foreach (string method in LogMethods)
            {
                if (string.Equals(lowered, method.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            // A qualified log method carries the log prefix in its own name, as LogError and LogInformation do.
            foreach (string prefix in LogPrefixes)
            {
                string trimmed = prefix.Trim();
                if (trimmed.Length == 0 || !lowered.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string rest = lowered.Substring(trimmed.Length);
                foreach (string method in LogMethods)
                {
                    string trimmedMethod = method.Trim();
                    if (trimmedMethod.Length > 0 && rest.StartsWith(trimmedMethod, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Builds the logging call matcher from the data markers, so no logging-library name is written in this file.
        /// </summary>
        /// <returns>The matcher.</returns>
        /// <exception cref="InvalidOperationException">The marker data holds no usable marker.</exception>
        private static Regex BuildLogCallPattern()
        {
            List<string> prefixes = Escaped(LogPrefixes);
            List<string> methods = Escaped(LogMethods);
            if (prefixes.Count == 0 || methods.Count == 0)
            {
                throw new InvalidOperationException("The logging marker data must name at least one log prefix and one log method.");
            }

            // The prefix must start a name (after a non-alphanumeric character) or a camel-case hump (an upper-case
            // letter, as in auditLog), so a word that merely ends in a prefix, such as catalog or dialog, is not a log call.
            // A method may carry the "log" prefix, as LogInformation and LogError do, so that prefix is optional and the
            // matcher never needs a second hard-coded spelling of every logging method.
            string pattern = "(?:(?<![A-Za-z0-9])|(?-i:(?=[A-Z])))(?:" + string.Join("|", prefixes) + ")\\s*(?:\\.|->|::)\\s*(?:log)?(?:"
                + string.Join("|", methods) + ")\\s*\\(|\\bprint\\s*\\(";
            return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
        }

        /// <summary>
        /// Escapes the markers so a marker that contains regular expression syntax matches literally.
        /// </summary>
        /// <param name="markers">The markers to escape.</param>
        /// <returns>The escaped markers, with blank entries dropped.</returns>
        private static List<string> Escaped(IReadOnlyList<string> markers)
        {
            List<string> escaped = new List<string>();
            foreach (string marker in markers)
            {
                if (!string.IsNullOrWhiteSpace(marker))
                {
                    escaped.Add(Regex.Escape(marker.Trim()));
                }
            }

            return escaped;
        }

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

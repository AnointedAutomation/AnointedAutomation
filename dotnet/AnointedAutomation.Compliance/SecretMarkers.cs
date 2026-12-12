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
    /// The safe-call markers as they are stored in <c>Resources/secret-safe-calls.json</c>.
    /// </summary>
    internal sealed class SecretSafeCallSet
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
        /// The calls that hash, fingerprint, mask or otherwise remove the value of their argument.
        /// </summary>
        [JsonPropertyName("safe-calls")]
        public List<string> SafeCalls { get; set; } = new List<string>();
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
        /// The wrapper matcher, built once on first use.
        /// </summary>
        private static readonly Lazy<Regex> LoadedSafeWrapperPattern = new Lazy<Regex>(BuildSafeWrapperPattern);

        /// <summary>
        /// The calls that remove the value of their argument.
        /// </summary>
        public static IReadOnlyList<string> SafeCalls => LoadedMarkers.Value.SafeCalls;

        /// <summary>
        /// What the marker data says it is for.
        /// </summary>
        public static string Description => LoadedMarkers.Value.Description;

        /// <summary>
        /// Matches a safe call such as <c>Hash(</c> or <c>Fingerprint(</c>, built from the marker data.
        /// </summary>
        public static Regex SafeWrapperPattern => LoadedSafeWrapperPattern.Value;

        /// <summary>
        /// Tells whether an argument sits inside one of the safe calls, so <c>Hash(secret)</c> is not a leak but
        /// <c>secret</c> on its own is.
        /// </summary>
        /// <param name="line">The line of code, with its string literals already stripped.</param>
        /// <param name="openParen">The index of the parenthesis that opens the log call.</param>
        /// <param name="argumentIndex">The index of the argument to test.</param>
        /// <returns>True when a safe call encloses the argument.</returns>
        public static bool IsWrappedInSafeCall(string line, int openParen, int argumentIndex)
        {
            foreach (Match wrapper in SafeWrapperPattern.Matches(line))
            {
                if (wrapper.Index < openParen || wrapper.Index > argumentIndex)
                {
                    continue;
                }

                int open = wrapper.Index + wrapper.Value.LastIndexOf('(');
                if (ClosingParen(line, open) > argumentIndex)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the parenthesis that closes the one at the given index.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="open">The index of the opening parenthesis.</param>
        /// <returns>The index of the closing parenthesis, or the end of the line when the call is not closed.</returns>
        private static int ClosingParen(string line, int open)
        {
            int depth = 0;
            for (int i = open; i < line.Length; i++)
            {
                if (line[i] == '(')
                {
                    depth++;
                }
                else if (line[i] == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return line.Length;
        }

        /// <summary>
        /// Builds the safe call matcher from the data markers, so no helper name is written in this file.
        /// </summary>
        /// <returns>The matcher.</returns>
        /// <exception cref="InvalidOperationException">The marker data holds no usable marker.</exception>
        private static Regex BuildSafeWrapperPattern()
        {
            List<string> escaped = new List<string>();
            foreach (string marker in SafeCalls)
            {
                if (!string.IsNullOrWhiteSpace(marker))
                {
                    escaped.Add(Regex.Escape(marker.Trim()));
                }
            }

            if (escaped.Count == 0)
            {
                throw new InvalidOperationException("The safe call marker data must name at least one call.");
            }

            return new Regex(
                "\\b(?:" + string.Join("|", escaped) + ")\\s*\\(",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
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

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The problems a team has agreed to fix later, so the CI gate fails only on a new one. A baseline holds the rule
    /// id, the page and the selector path of each accepted finding: a fixed problem drops out of the list, and a new
    /// problem on a known element is not hidden by it.
    /// </summary>
    public sealed class A11yBaseline
    {
        /// <summary>The only baseline file format this version reads.</summary>
        public const int CurrentVersion = 1;

        private readonly SortedSet<string> _keys;

        /// <summary>Creates a baseline from its keys; the parser calls this.</summary>
        /// <param name="keys">The sorted keys. Not null.</param>
        private A11yBaseline(SortedSet<string> keys)
        {
            _keys = keys;
        }

        /// <summary>How many findings the baseline accepts.</summary>
        public int Count { get { return _keys.Count; } }

        /// <summary>A baseline that accepts nothing, so every finding counts as new.</summary>
        public static A11yBaseline Empty { get { return new A11yBaseline(new SortedSet<string>(StringComparer.Ordinal)); } }

        /// <summary>Tells whether the baseline accepts a finding.</summary>
        /// <param name="finding">The finding from the current run.</param>
        /// <returns>True when the rule, page and path are all in the baseline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        public bool Contains(A11yFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }

            return _keys.Contains(Key(finding.RuleId, finding.PageUrl, finding.Path));
        }

        /// <summary>
        /// Builds a stable fingerprint for a finding. The fingerprint ignores host (uses path and query) and normalizes
        /// whitespace in the selector, so the same element on staging and prod shares a baseline entry.
        /// </summary>
        /// <param name="finding">The finding. Not null.</param>
        /// <returns>The lowercase hex SHA-256 fingerprint.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        public static string Fingerprint(A11yFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }

            string pagePath = finding.PageUrl;
            Uri? parsed;
            if (Uri.TryCreate(finding.PageUrl, UriKind.Absolute, out parsed))
            {
                pagePath = parsed.PathAndQuery;
            }

            string selector = NormalizeSelector(finding.Path);
            string snippetHash = Sha256Hex(finding.Snippet);
            string value = finding.RuleId + "\n" + pagePath + "\n" + selector + "\n" + snippetHash;
            return Sha256Hex(value);
        }

        /// <summary>Builds a baseline from the findings of a run that a team has accepted.</summary>
        /// <param name="findings">The accepted findings. Not null.</param>
        /// <returns>The baseline, in a stable order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="findings"/> is null.</exception>
        public static A11yBaseline FromFindings(IEnumerable<A11yFinding> findings)
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            SortedSet<string> keys = new SortedSet<string>(StringComparer.Ordinal);
            foreach (A11yFinding finding in findings)
            {
                keys.Add(Key(finding.RuleId, finding.PageUrl, finding.Path));
            }

            return new A11yBaseline(keys);
        }

        /// <summary>Reads a baseline file.</summary>
        /// <param name="json">The file text.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="ArgumentException">The text is blank, is not JSON, or is not a version 1 baseline.</exception>
        public static A11yBaseline Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("A baseline needs its JSON text.", nameof(json));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("A11yBaseline.Parse: the baseline text is not JSON, so the baseline cannot load.", exception);
                throw new ArgumentException("The baseline is not valid JSON: " + exception.Message, nameof(json), exception);
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("A baseline is a JSON object.", nameof(json));
                }

                JsonElement version;
                if (!root.TryGetProperty("version", out version)
                    || version.ValueKind != JsonValueKind.Number
                    || !version.TryGetInt32(out int number)
                    || number != CurrentVersion)
                {
                    throw new ArgumentException(
                        "A baseline must carry \"version\": " + CurrentVersion + ".",
                        nameof(json));
                }

                JsonElement findings;
                if (!root.TryGetProperty("findings", out findings) || findings.ValueKind != JsonValueKind.Array)
                {
                    throw new ArgumentException("A baseline must carry a findings array.", nameof(json));
                }

                SortedSet<string> keys = new SortedSet<string>(StringComparer.Ordinal);
                foreach (JsonElement entry in findings.EnumerateArray())
                {
                    string ruleId = ReadString(entry, "ruleId");
                    string pageUrl = ReadString(entry, "pageUrl");
                    string path = ReadString(entry, "path");
                    keys.Add(Key(ruleId, pageUrl, path));
                }

                return new A11yBaseline(keys);
            }
        }

        /// <summary>Writes the baseline as JSON, in a stable order, so a commit diff shows only a real change.</summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            StringBuilder json = new StringBuilder();
            json.Append("{\n  \"version\": ");
            json.Append(CurrentVersion);
            json.Append(",\n  \"findings\": [");

            bool first = true;
            foreach (string key in _keys)
            {
                int firstBar = key.IndexOf('|');
                int lastBar = key.LastIndexOf('|');
                string ruleId = key.Substring(0, firstBar);
                string pageUrl = key.Substring(firstBar + 1, lastBar - firstBar - 1);
                string path = key.Substring(lastBar + 1);

                json.Append(first ? "\n" : ",\n");
                first = false;
                json.Append("    { \"ruleId\": ");
                json.Append(JsonSerializer.Serialize(ruleId));
                json.Append(", \"pageUrl\": ");
                json.Append(JsonSerializer.Serialize(pageUrl));
                json.Append(", \"path\": ");
                json.Append(JsonSerializer.Serialize(path));
                json.Append(" }");
            }

            json.Append(first ? "]\n}\n" : "\n  ]\n}\n");
            return json.ToString();
        }

        /// <summary>The key of one accepted finding.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="pageUrl">The page URL.</param>
        /// <param name="path">The selector path.</param>
        /// <returns>The key.</returns>
        private static string Key(string ruleId, string pageUrl, string path)
        {
            return ruleId + "|" + pageUrl + "|" + path;
        }

        /// <summary>Normalizes a selector by collapsing whitespace runs to one space.</summary>
        /// <param name="selector">The selector.</param>
        /// <returns>The normalized selector.</returns>
        private static string NormalizeSelector(string selector)
        {
            if (string.IsNullOrEmpty(selector))
            {
                throw new ArgumentException("A selector is required.", nameof(selector));
            }

            StringBuilder builder = new StringBuilder(selector.Length);
            bool space = false;
            for (int i = 0; i < selector.Length; i++)
            {
                char c = selector[i];
                if (char.IsWhiteSpace(c))
                {
                    if (!space && builder.Length > 0)
                    {
                        builder.Append(' ');
                        space = true;
                    }
                    continue;
                }

                builder.Append(c);
                space = false;
            }

            return builder.ToString().Trim();
        }

        /// <summary>Reads a required string property.</summary>
        /// <param name="element">The object to read.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The property is missing or blank.</exception>
        private static string ReadString(JsonElement element, string name)
        {
            JsonElement value;
            string? text = element.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A baseline finding needs a " + name + ".");
            }

            return text;
        }

        /// <summary>Returns the lowercase hex SHA-256 of a UTF-8 string.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The hex digest.</returns>
        private static string Sha256Hex(string value)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(value);
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder hex = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    hex.Append(hash[i].ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
        }
    }
}

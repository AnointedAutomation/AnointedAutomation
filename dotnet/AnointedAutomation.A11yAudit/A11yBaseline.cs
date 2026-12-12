// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The problems a team has agreed to fix later, so the CI gate fails only on a new one. A baseline holds one
    /// fingerprint per accepted finding: the rule id, the page path without the host (so staging and production share a
    /// baseline), the selector with its whitespace collapsed, and a hash of the snippet. A fixed problem drops out of the
    /// list, a moved element keeps its entry only when its snippet hash still matches, and the file is sorted and unique
    /// so two runs over one site write the same bytes.
    /// </summary>
    public sealed class A11yBaseline
    {
        /// <summary>The only baseline file format this version reads.</summary>
        public const int CurrentVersion = 1;

        /// <summary>The tool name every baseline file carries, so a stray JSON file is not read as one.</summary>
        public const string ToolName = "anointed-a11y";

        private readonly SortedSet<string> _fingerprints;

        /// <summary>Creates a baseline from its fingerprints; the parser and the writer call this.</summary>
        /// <param name="fingerprints">The fingerprints. Not null.</param>
        private A11yBaseline(SortedSet<string> fingerprints)
        {
            _fingerprints = fingerprints;
        }

        /// <summary>A baseline that accepts nothing, so every finding counts as new.</summary>
        public static A11yBaseline Empty
        {
            get { return new A11yBaseline(new SortedSet<string>(StringComparer.Ordinal)); }
        }

        /// <summary>How many findings the baseline accepts.</summary>
        public int Count
        {
            get { return _fingerprints.Count; }
        }

        /// <summary>Reads a baseline file.</summary>
        /// <param name="path">The path of the baseline. Not null or blank.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="ArgumentException">The path is blank or the file is not a version 1 baseline.</exception>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        public static A11yBaseline Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A baseline needs a file path.", nameof(path));
            }

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (IOException exception)
            {
                LogMessage.Error("A11yBaseline.Load: could not read the baseline file " + path, exception);
                throw;
            }

            return Parse(json);
        }

        /// <summary>Writes a baseline file from every failed finding of a run.</summary>
        /// <param name="path">The path to write. Not null or blank.</param>
        /// <param name="result">The run whose failures the baseline accepts. Not null.</param>
        /// <exception cref="ArgumentException">The path is blank.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public static void Write(string path, A11ySiteResult result)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A baseline needs a file path.", nameof(path));
            }
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            try
            {
                File.WriteAllText(path, FromResult(result).ToJson(), new UTF8Encoding(false));
            }
            catch (IOException exception)
            {
                LogMessage.Error("A11yBaseline.Write: could not write the baseline file " + path, exception);
                throw;
            }
        }

        /// <summary>Reads a baseline document.</summary>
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

                JsonElement fingerprints;
                if (!root.TryGetProperty("fingerprints", out fingerprints) || fingerprints.ValueKind != JsonValueKind.Array)
                {
                    throw new ArgumentException("A baseline must carry a fingerprints array.", nameof(json));
                }

                SortedSet<string> set = new SortedSet<string>(StringComparer.Ordinal);
                foreach (JsonElement entry in fingerprints.EnumerateArray())
                {
                    if (entry.ValueKind != JsonValueKind.String)
                    {
                        throw new ArgumentException("A baseline fingerprint is a string.", nameof(json));
                    }

                    string? value = entry.GetString();
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new ArgumentException("A baseline fingerprint cannot be blank.", nameof(json));
                    }

                    set.Add(value);
                }

                return new A11yBaseline(set);
            }
        }

        /// <summary>Builds a baseline from the failed findings of a run.</summary>
        /// <param name="result">The run. Not null.</param>
        /// <returns>The baseline, in a stable order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public static A11yBaseline FromResult(A11ySiteResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            SortedSet<string> set = new SortedSet<string>(StringComparer.Ordinal);
            IReadOnlyList<A11yFinding> findings = A11yFindings.All(result);
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].status == A11yStatus.Failed)
                {
                    set.Add(Fingerprint(findings[i]));
                }
            }

            return new A11yBaseline(set);
        }

        /// <summary>Lists the failed findings of a run that the baseline does not accept: the ones the gate counts.</summary>
        /// <param name="result">The run. Not null.</param>
        /// <returns>The new failed findings, in the order of the run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public IReadOnlyList<A11yFinding> NewFindings(A11ySiteResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            IReadOnlyList<A11yFinding> all = A11yFindings.All(result);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].status == A11yStatus.Failed && !Contains(all[i]))
                {
                    findings.Add(all[i]);
                }
            }

            return findings.AsReadOnly();
        }

        /// <summary>Tells whether the baseline accepts a finding.</summary>
        /// <param name="finding">The finding from the current run. Not null.</param>
        /// <returns>True when the baseline holds the finding's fingerprint.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        public bool Contains(A11yFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }

            return _fingerprints.Contains(Fingerprint(finding));
        }

        /// <summary>
        /// Reads the fingerprint of a finding: the lowercase hex SHA-256 of the rule id, the page path without the host,
        /// the selector and a hash of the snippet, each on its own line.
        /// </summary>
        /// <param name="finding">The finding. Not null.</param>
        /// <returns>The 64-character fingerprint.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        /// <exception cref="ArgumentException">The finding's page URL is not absolute.</exception>
        public static string Fingerprint(A11yFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }

            Uri? uri = null;
            if (!Uri.TryCreate(finding.PageUrl, UriKind.Absolute, out uri) || uri == null)
            {
                throw new ArgumentException(
                    "A fingerprint needs the absolute page URL of the finding, not '" + finding.PageUrl + "'.",
                    nameof(finding));
            }

            string pagePath = uri.AbsolutePath + uri.Query;
            return Sha256Hex(
                finding.RuleId + "\n" + pagePath + "\n" + NormalizeSelector(finding.Path) + "\n" + Sha256Hex(finding.Snippet));
        }

        /// <summary>Writes the baseline as JSON, in a stable order, so a commit diff shows only a real change.</summary>
        /// <returns>The JSON text, ending with one newline.</returns>
        public string ToJson()
        {
            StringBuilder json = new StringBuilder();
            json.Append("{\n  \"tool\": \"");
            json.Append(ToolName);
            json.Append("\",\n  \"version\": ");
            json.Append(CurrentVersion.ToString(CultureInfo.InvariantCulture));
            json.Append(",\n  \"fingerprints\": [");

            bool first = true;
            foreach (string fingerprint in _fingerprints)
            {
                json.Append(first ? "\n    " : ",\n    ");
                first = false;
                json.Append('"');
                json.Append(fingerprint);
                json.Append('"');
            }

            json.Append(first ? "]\n}\n" : "\n  ]\n}\n");
            return json.ToString();
        }

        /// <summary>Collapses runs of whitespace in a selector to one space, so the same path fingerprints the same.</summary>
        /// <param name="selector">The selector path.</param>
        /// <returns>The normalized selector.</returns>
        private static string NormalizeSelector(string selector)
        {
            StringBuilder normalized = new StringBuilder(selector.Length);
            bool space = false;
            for (int i = 0; i < selector.Length; i++)
            {
                char character = selector[i];
                if (char.IsWhiteSpace(character))
                {
                    space = true;
                    continue;
                }

                if (space && normalized.Length > 0)
                {
                    normalized.Append(' ');
                }
                space = false;
                normalized.Append(character);
            }

            return normalized.ToString();
        }

        /// <summary>Hashes text with SHA-256 and writes the hash as lowercase hex.</summary>
        /// <param name="text">The text. Not null.</param>
        /// <returns>The 64-character hash.</returns>
        private static string Sha256Hex(string text)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
            StringBuilder hex = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                hex.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            }

            return hex.ToString();
        }
    }
}

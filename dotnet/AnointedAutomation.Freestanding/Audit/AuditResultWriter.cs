// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// Writes an <see cref="AuditResult" /> as machine-readable JSON.
    /// </summary>
    public static class AuditResultWriter
    {
        /// <summary>
        /// Formats the result as JSON.
        /// </summary>
        /// <param name="result">The audit result.</param>
        /// <returns>The JSON text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when result is null.</exception>
        public static string ToJson(AuditResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            Dictionary<string, object> root = new Dictionary<string, object>();
            root["imageSha256"] = result.ImageSha256;
            root["elfSha256"] = result.ElfSha256;
            root["verdict"] = result.Verdict;
            root["symbols"] = BuildSymbols(result.Symbols);
            root["objects"] = BuildObjects(result.Objects);
            root["findings"] = BuildFindings(result.Findings);

            JsonSerializerOptions options = new JsonSerializerOptions();
            options.WriteIndented = true;
            return JsonSerializer.Serialize(root, options);
        }

        /// <summary>
        /// Writes the result JSON to a file.
        /// </summary>
        /// <param name="result">The audit result.</param>
        /// <param name="outPath">The output path.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when outPath is empty.</exception>
        public static void Write(AuditResult result, string outPath)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (outPath == null)
            {
                throw new ArgumentNullException(nameof(outPath));
            }

            if (string.Equals(outPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The output path must not be empty.", nameof(outPath));
            }

            string json = ToJson(result);
            File.WriteAllText(outPath, json);
        }

        private static List<string> BuildAllowedSymbols(IReadOnlyList<string> allowedSymbols)
        {
            List<string> list = new List<string>(allowedSymbols.Count);
            for (int i = 0; i < allowedSymbols.Count; i++)
            {
                list.Add(allowedSymbols[i]);
            }

            return list;
        }

        private static List<Dictionary<string, object>> BuildFindings(IReadOnlyList<AuditFinding> findings)
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>(findings.Count);
            for (int i = 0; i < findings.Count; i++)
            {
                AuditFinding finding = findings[i];
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["code"] = finding.Code;
                item["message"] = finding.Message;
                item["symbol"] = finding.Symbol;
                list.Add(item);
            }

            return list;
        }

        private static List<Dictionary<string, object>> BuildObjects(IReadOnlyList<LinkMapObject> objects)
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>(objects.Count);
            for (int i = 0; i < objects.Count; i++)
            {
                LinkMapObject obj = objects[i];
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["file"] = obj.File;
                item["sha256"] = obj.Sha256;
                item["allowedSymbols"] = BuildAllowedSymbols(obj.AllowedSymbols);
                list.Add(item);
            }

            return list;
        }

        private static List<Dictionary<string, object>> BuildSymbols(IReadOnlyList<LinkMapEntry> symbols)
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>(symbols.Count);
            for (int i = 0; i < symbols.Count; i++)
            {
                LinkMapEntry entry = symbols[i];
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["name"] = entry.Name;
                item["address"] = entry.Address;
                item["size"] = entry.Size;
                item["section"] = entry.Section;
                item["provenance"] = entry.Provenance;
                list.Add(item);
            }

            return list;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Writes the findings as the JSON the issue names: an array of rule id, severity, path, line, column and message.
    /// </summary>
    internal static class JsonReport
    {
        /// <summary>
        /// Writes the findings as indented JSON.
        /// </summary>
        /// <param name="findings">The findings, in run order.</param>
        /// <returns>The document.</returns>
        public static string Write(IReadOnlyList<Finding> findings)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartArray();
                    foreach (Finding finding in findings)
                    {
                        json.WriteStartObject();
                        json.WriteString("ruleId", finding.RuleId);
                        json.WriteString("severity", finding.SeverityText);
                        json.WriteString("path", finding.Path);
                        json.WriteNumber("line", finding.line);
                        json.WriteNumber("column", finding.column);
                        json.WriteString("message", finding.Message);
                        json.WriteEndObject();
                    }

                    json.WriteEndArray();
                }

                return System.Text.Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The organization data a report is filled from, as one JSON object. A template field names a value by path, so
    /// the same data fills a JSON-defined template and a YAML-defined template alike. The data is read once and never
    /// changes, and no network call is made.
    /// </summary>
    public sealed class ProgramData
    {
        private readonly JsonElement jsonRoot;

        private ProgramData(JsonElement jsonRoot)
        {
            this.jsonRoot = jsonRoot;
        }

        /// <summary>Reads program data from a JSON object.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The program data.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="json"/> is blank.</exception>
        /// <exception cref="GrantKitFormatException">An object repeats a key, or text follows the value.</exception>
        /// <exception cref="System.Text.Json.JsonException">The text is not valid JSON.</exception>
        public static ProgramData FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The program data JSON is blank.", nameof(json));
            }

            _ = JsonTemplateReader.Read(json);
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return new ProgramData(document.RootElement.Clone());
            }
        }

        /// <summary>The program data as one JSON element, for the path resolver and the transform runner.</summary>
        internal JsonElement JsonRoot
        {
            get { return jsonRoot; }
        }
    }
}

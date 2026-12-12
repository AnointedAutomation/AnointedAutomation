// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Loads a funder report template from JSON or from the documented YAML subset. Both formats give the same
    /// <see cref="ReportTemplate"/> model, and every rule is checked before the model is built.
    /// </summary>
    public static class TemplateLoader
    {
        /// <summary>Loads a template written in JSON.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The validated template.</returns>
        /// <exception cref="ArgumentException"><paramref name="json"/> is blank.</exception>
        /// <exception cref="GrantKitFormatException">The text breaks a template rule, with the line and column.</exception>
        /// <exception cref="System.Text.Json.JsonException">The text is not valid JSON.</exception>
        public static ReportTemplate FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The JSON template text is blank.", nameof(json));
            }
            TemplateNode root = JsonTemplateReader.Read(json);
            return new TemplateBuilder(TransformRegistry.IsKnown).Build(root);
        }

        /// <summary>Loads a template written in the documented YAML subset.</summary>
        /// <param name="yaml">The whole YAML text. Not blank.</param>
        /// <returns>The validated template.</returns>
        /// <exception cref="ArgumentException"><paramref name="yaml"/> is blank.</exception>
        /// <exception cref="GrantKitFormatException">
        /// The text breaks a template rule or uses YAML outside the subset, with the line and column.
        /// </exception>
        public static ReportTemplate FromYaml(string yaml)
        {
            if (yaml == null)
            {
                throw new ArgumentNullException(nameof(yaml));
            }
            if (string.IsNullOrWhiteSpace(yaml))
            {
                throw new ArgumentException("The YAML template text is blank.", nameof(yaml));
            }
            TemplateNode root = YamlSubsetReader.Read(yaml);
            return new TemplateBuilder(TransformRegistry.IsKnown).Build(root);
        }
    }
}

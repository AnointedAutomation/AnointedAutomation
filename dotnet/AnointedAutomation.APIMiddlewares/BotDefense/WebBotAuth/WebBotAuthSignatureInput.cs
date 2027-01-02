// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// One signature from a Signature-Input header: its label, the component identifiers it covers (as written,
    /// including any parameters) and its parameters. <see cref="RawValue"/> is the serialized inner list plus
    /// parameters, which is exactly what the signature base's <c>@signature-params</c> line must contain.
    /// </summary>
    public sealed class WebBotAuthSignatureInput
    {
        /// <summary>Creates a parsed signature input.</summary>
        /// <param name="label">The signature label, for example sig1.</param>
        /// <param name="components">The covered component identifiers as written.</param>
        /// <param name="parameters">The signature parameters.</param>
        /// <param name="rawValue">The serialized inner list plus parameters.</param>
        public WebBotAuthSignatureInput(string label, IReadOnlyList<string> components, IReadOnlyDictionary<string, string> parameters, string rawValue)
        {
            Label = label;
            Components = components;
            Parameters = parameters;
            RawValue = rawValue;
        }

        /// <summary>The covered component identifiers as written, for example <c>@authority</c> or <c>"content-digest";sf</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Components { get; }

        /// <summary>The signature label.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Label { get; }

        /// <summary>The signature parameters (created, expires, keyid, alg, nonce and so on).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyDictionary<string, string> Parameters { get; }

        /// <summary>The serialized inner list plus parameters, used verbatim for <c>@signature-params</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string RawValue { get; }

        /// <summary>Strips quotes and parameters from a component identifier, so <c>"content-digest";sf</c> becomes <c>content-digest</c>.</summary>
        /// <param name="component">The identifier as written.</param>
        /// <returns>The bare identifier.</returns>
        public static string ComponentName(string component)
        {
            string value = component.Trim();
            if (value.StartsWith("\"", StringComparison.Ordinal))
            {
                int closeQuote = WebBotAuthSignatureParser.FindClosingQuote(value);
                if (closeQuote > 0)
                {
                    value = WebBotAuthSignatureParser.Unquote(value.Substring(0, closeQuote + 1));
                }
            }
            int semicolon = value.IndexOf(';');
            return semicolon < 0 ? value.Trim() : value.Substring(0, semicolon).Trim();
        }

        /// <summary>Whether the covered components include a component name, ignoring any parameters.</summary>
        /// <param name="name">The component name, for example @authority.</param>
        /// <returns>True when covered.</returns>
        public bool Covers(string name)
        {
            return Components.Any(component => string.Equals(ComponentName(component), name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Reads one parameter, or null when it is absent.</summary>
        /// <param name="name">The parameter name (case-insensitive).</param>
        /// <returns>The parameter value, or null. A bare parameter returns an empty string.</returns>
        public string? Parameter(string name)
        {
            string? value;
            return Parameters.TryGetValue(name, out value) ? value : null;
        }
    }
}

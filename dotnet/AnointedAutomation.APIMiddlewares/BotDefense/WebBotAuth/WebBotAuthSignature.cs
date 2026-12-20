// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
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

        /// <summary>The signature label.</summary>
        public string Label { get; }

        /// <summary>The covered component identifiers as written, for example <c>@authority</c> or <c>"content-digest";sf</c>.</summary>
        public IReadOnlyList<string> Components { get; }

        /// <summary>The signature parameters (created, expires, keyid, alg, nonce and so on).</summary>
        public IReadOnlyDictionary<string, string> Parameters { get; }

        /// <summary>The serialized inner list plus parameters, used verbatim for <c>@signature-params</c>.</summary>
        public string RawValue { get; }

        /// <summary>Reads one parameter, or null when it is absent.</summary>
        /// <param name="name">The parameter name (case-insensitive).</param>
        /// <returns>The parameter value, or null. A bare parameter returns an empty string.</returns>
        public string? Parameter(string name)
        {
            string? value;
            return Parameters.TryGetValue(name, out value) ? value : null;
        }

        /// <summary>Whether the covered components include a component name, ignoring any parameters.</summary>
        /// <param name="name">The component name, for example @authority.</param>
        /// <returns>True when covered.</returns>
        public bool Covers(string name)
        {
            foreach (string component in Components)
            {
                if (string.Equals(ComponentName(component), name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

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
    }

    /// <summary>
    /// Parses the Signature-Input, Signature and Signature-Agent headers of an HTTP Message Signature request
    /// (RFC 9421 structure, as used by the IETF Web Bot Auth draft). The parser is deliberately structural: it
    /// rejects malformed input instead of guessing, and it never verifies anything by itself.
    /// </summary>
    public static class WebBotAuthSignatureParser
    {

        /// <summary>
        /// Builds the RFC 9421 signature base for one signature input: one line per covered component, then the
        /// <c>@signature-params</c> line.
        /// </summary>
        /// <param name="request">The request that was signed.</param>
        /// <param name="input">The parsed signature input.</param>
        /// <returns>The UTF-8 signature base bytes.</returns>
        /// <exception cref="FormatException">A covered component is neither a known derived component nor a request header.</exception>
        public static byte[] BuildSignatureBase(WebBotAuthRequest request, WebBotAuthSignatureInput input)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }
            Uri? target;
            if (!Uri.TryCreate(request.TargetUri, UriKind.Absolute, out target))
            {
                throw new FormatException("The target URI is not absolute.");
            }
            StringBuilder baseText = new StringBuilder();
            foreach (string component in input.Components)
            {
                string name = WebBotAuthSignatureInput.ComponentName(component);
                string value;
                if (name.StartsWith("@", StringComparison.Ordinal))
                {
                    value = Derived(request, target, name);
                }
                else
                {
                    value = HeaderValue(request, name);
                }
                baseText.Append(component).Append(": ").Append(value).Append('\n');
            }
            baseText.Append("\"@signature-params\": ").Append(input.RawValue);
            return Encoding.UTF8.GetBytes(baseText.ToString());
        }

        /// <summary>
        /// Reads Signature-Agent, which names the agent's key directory origin. The draft sends a structured-field
        /// string, so quotes are stripped; a bare URL is accepted too.
        /// </summary>
        /// <param name="header">The Signature-Agent header value.</param>
        /// <returns>The agent URI, or null when the header is absent or blank.</returns>
        /// <exception cref="FormatException">The value is not an absolute http(s) URI.</exception>
        public static string? ParseSignatureAgent(string? header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                return null;
            }
            string value = header.Trim();
            int comma = value.IndexOf(',');
            if (comma >= 0)
            {
                value = value.Substring(0, comma).Trim();
            }
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = Unquote(value);
            }
            Uri? uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || !IsHttpScheme(uri))
            {
                throw new FormatException("Signature-Agent is not an absolute http(s) URI.");
            }
            return uri.GetLeftPart(UriPartial.Authority);
        }
        private static List<string> ParseSignatureInputComponents(string label, string inner)
        {
            List<string> components = new List<string>();
            foreach (string component in SplitInnerList(inner))
            {
                string trimmed = component.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }
                int closeQuote = trimmed[0] == '"' ? FindClosingQuote(trimmed) : -1;
                if (closeQuote < 1 || (closeQuote + 1 < trimmed.Length && trimmed[closeQuote + 1] != ';'))
                {
                    throw new FormatException("Signature-Input component '" + trimmed + "' is not a quoted string.");
                }
                // The identifier is kept exactly as written (quotes and parameters included), because the
                // signature base must reproduce it byte for byte.
                components.Add(trimmed);
            }
            return components;
        }

        /// <summary>Parses one Signature-Input item.</summary>
        /// <param name="item">The Signature-Input item.</param>
        /// <returns>The parsed input.</returns>
        /// <exception cref="FormatException">The item is not a valid inner list with parameters.</exception>
        private static WebBotAuthSignatureInput ParseSignatureInputItem(string item)
        {
            int equals = item.IndexOf('=');
            if (equals <= 0)
            {
                throw new FormatException("Signature-Input item has no label.");
            }
            string label = item.Substring(0, equals).Trim();
            string value = item.Substring(equals + 1).Trim();
            if (label.Length == 0 || value.Length == 0 || value[0] != '(')
            {
                throw new FormatException("Signature-Input item '" + label + "' has no inner list.");
            }
            int close = FindClosingParenthesis(value);
            if (close < 0)
            {
                throw new FormatException("Signature-Input item '" + label + "' has an unterminated inner list.");
            }
            string inner = value.Substring(1, close - 1);
            string parameters = value.Substring(close + 1);
            List<string> components = ParseSignatureInputComponents(label, inner);
            if (components.Count == 0)
            {
                throw new FormatException("Signature-Input item '" + label + "' covers no components.");
            }
            return new WebBotAuthSignatureInput(label, components, ParseParameters(parameters), value);
        }

        /// <summary>Parses a Signature-Input header into its labelled signatures.</summary>
        /// <param name="header">The Signature-Input header value.</param>
        /// <returns>The parsed inputs, in header order.</returns>
        /// <exception cref="FormatException">The header is not a valid structured field of inner lists with parameters.</exception>
        public static IReadOnlyList<WebBotAuthSignatureInput> ParseSignatureInput(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                throw new FormatException("Signature-Input is empty.");
            }
            List<WebBotAuthSignatureInput> inputs = new List<WebBotAuthSignatureInput>();
            foreach (string item in SplitTopLevel(header))
            {
                inputs.Add(ParseSignatureInputItem(item));
            }
            if (inputs.Count == 0)
            {
                throw new FormatException("Signature-Input names no signature.");
            }
            return inputs;
        }

        /// <summary>Parses a Signature header into a label to signature-bytes map.</summary>
        /// <param name="header">The Signature header value.</param>
        /// <returns>The signatures by label (case-insensitive).</returns>
        /// <exception cref="FormatException">A signature is not a valid byte sequence.</exception>
        public static IReadOnlyDictionary<string, byte[]> ParseSignatures(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                throw new FormatException("Signature is empty.");
            }
            Dictionary<string, byte[]> signatures = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string item in SplitTopLevel(header))
            {
                int equals = item.IndexOf('=');
                if (equals <= 0)
                {
                    throw new FormatException("Signature item has no label.");
                }
                string label = item.Substring(0, equals).Trim();
                string value = item.Substring(equals + 1).Trim();
                if (value.Length < 2 || value[0] != ':' || value[value.Length - 1] != ':')
                {
                    throw new FormatException("Signature '" + label + "' is not a byte sequence.");
                }
                string encoded = value.Substring(1, value.Length - 2);
                byte[] buffer = new byte[encoded.Length / 4 * 3 + 3];
                int written;
                if (!Convert.TryFromBase64String(encoded, buffer, out written))
                {
                    throw new FormatException("Signature '" + label + "' is not valid base64.");
                }
                signatures[label] = buffer.AsSpan(0, written).ToArray();
            }
            if (signatures.Count == 0)
            {
                throw new FormatException("Signature names no signature.");
            }
            return signatures;
        }

        internal static int FindClosingQuote(string value)
        {
            for (int i = 1; i < value.Length; i++)
            {
                if (value[i] == '\\')
                {
                    i++;
                    continue;
                }
                if (value[i] == '"')
                {
                    return i;
                }
            }
            return -1;
        }

        internal static string Unquote(string quoted)
        {
            string inner = quoted.Substring(1, quoted.Length - 2);
            return inner.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static string Authority(Uri target)
        {
            string host = target.Host.ToLowerInvariant();
            bool defaultPort = (string.Equals(target.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal) && target.Port == 443)
                || (string.Equals(target.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && target.Port == 80);
            return defaultPort ? host : host + ":" + target.Port.ToString(CultureInfo.InvariantCulture);
        }

        private static string SignatureAgent(WebBotAuthRequest request)
        {
            string? agent = request.Header("Signature-Agent");
            if (agent == null)
            {
                throw new FormatException("@signature-agent is covered but Signature-Agent is absent.");
            }
            return agent.Trim();
        }

        private static string PathValue(Uri target)
        {
            if (string.IsNullOrEmpty(target.AbsolutePath))
            {
                return "/";
            }
            return target.AbsolutePath;
        }

        private static string QueryValue(Uri target)
        {
            if (string.IsNullOrEmpty(target.Query))
            {
                return "?";
            }
            return target.Query;
        }

        private static string Derived(WebBotAuthRequest request, Uri target, string name)
        {
            switch (name.ToLowerInvariant())
            {
                case "@authority":
                    return Authority(target);
                case "@target-uri":
                    return request.TargetUri;
                case "@method":
                    return request.Method;
                case "@path":
                    return PathValue(target);
                case "@query":
                    return QueryValue(target);
                case "@scheme":
                    return target.Scheme;
                case "@signature-agent":
                    return SignatureAgent(request);
                default:
                    throw new FormatException("Unsupported derived component " + name + ".");
            }
        }

        private static int FindClosingParenthesis(string value)
        {
            bool inQuote = false;
            for (int i = 1; i < value.Length; i++)
            {
                char current = value[i];
                if (current == '\\' && inQuote)
                {
                    i++;
                    continue;
                }
                if (current == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (!inQuote && current == ')')
                {
                    return i;
                }
            }
            return -1;
        }

        private static string HeaderValue(WebBotAuthRequest request, string name)
        {
            string? value = request.Header(name);
            if (value == null)
            {
                throw new FormatException("Covered header '" + name + "' is absent.");
            }
            // RFC 9421: field values are trimmed and multiple field lines are joined with ", ".
            string[] parts = value.Split(',');
            StringBuilder joined = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    joined.Append(", ");
                }
                joined.Append(parts[i].Trim());
            }
            return joined.ToString();
        }

        private static bool IsHttpScheme(Uri uri)
        {
            return string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)
                || string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal);
        }

        private static IReadOnlyDictionary<string, string> ParseParameters(string parameters)
        {
            Dictionary<string, string> parsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(parameters))
            {
                return parsed;
            }
            foreach (string part in SplitParameters(parameters.TrimStart(';')))
            {
                string item = part.Trim();
                if (item.Length == 0)
                {
                    continue;
                }
                int equals = item.IndexOf('=');
                if (equals < 0)
                {
                    parsed[item] = string.Empty;
                    continue;
                }
                string name = item.Substring(0, equals).Trim();
                string value = item.Substring(equals + 1).Trim();
                if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                {
                    value = Unquote(value);
                }
                parsed[name] = value;
            }
            return parsed;
        }

        private static IEnumerable<string> SplitInnerList(string inner)
        {
            List<string> items = new List<string>();
            int start = 0;
            bool inQuote = false;
            for (int i = 0; i < inner.Length; i++)
            {
                char current = inner[i];
                if (current == '\\' && inQuote)
                {
                    i++;
                    continue;
                }
                if (current == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (!inQuote && (current == ' ' || current == '\t'))
                {
                    items.Add(inner.Substring(start, i - start));
                    start = i + 1;
                }
            }
            items.Add(inner.Substring(start));
            return items;
        }

        private static IEnumerable<string> SplitParameters(string value)
        {
            List<string> items = new List<string>();
            int start = 0;
            bool inQuote = false;
            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];
                if (current == '\\' && inQuote)
                {
                    i++;
                    continue;
                }
                if (current == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (!inQuote && current == ';')
                {
                    items.Add(value.Substring(start, i - start));
                    start = i + 1;
                }
            }
            items.Add(value.Substring(start));
            return items;
        }

        private static IEnumerable<string> SplitTopLevel(string value)
        {
            List<string> items = new List<string>();
            int start = 0;
            bool inQuote = false;
            int depth = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];
                if (current == '\\' && inQuote)
                {
                    i++;
                    continue;
                }
                if (current == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (inQuote)
                {
                    continue;
                }
                if (current == '(')
                {
                    depth++;
                    continue;
                }
                if (current == ')')
                {
                    depth--;
                    continue;
                }
                if (current == ',' && depth == 0)
                {
                    items.Add(value.Substring(start, i - start));
                    start = i + 1;
                }
            }
            items.Add(value.Substring(start));
            return items;
        }
    }
}

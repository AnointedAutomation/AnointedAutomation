// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>Masks secrets in connection strings, data source names (DSNs) and error text.</summary>
    public static class ConnectionStringRedactor
    {
        private static readonly HashSet<string> KnownKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "application name",
            "command timeout",
            "connect timeout",
            "data source",
            "database",
            "datasource",
            "encrypt",
            "host",
            "initial catalog",
            "integrated security",
            "persist security info",
            "port",
            "provider",
            "server",
            "ssl",
            "sslmode",
            "timeout",
            "trustservercertificate",
            "uid",
            "user",
            "user id",
            "username"
        };
        private static readonly string[] SecretKeys = new string[] { "password", "pwd", "secret", "token", "apikey", "api_key" };

        /// <summary>Replaces known secret keys and URI passwords in a connection string with *****.</summary>
        /// <param name="connectionString">The connection string or DSN to redact.</param>
        /// <returns>The redacted text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the text is null.</exception>
        public static string Redact(string connectionString)
        {
            if (connectionString == null)
            {
                throw new ArgumentNullException(nameof(connectionString));
            }

            if (connectionString.Length == 0)
            {
                return string.Empty;
            }

            string uriRedacted = RedactUriPassword(connectionString);
            return RedactKeyValuePairs(uriRedacted);
        }

        /// <summary>Replaces every occurrence of a secret value with *****.</summary>
        /// <param name="text">The text to redact.</param>
        /// <param name="secret">The secret value; must not be empty.</param>
        /// <returns>The redacted text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the text is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the secret is empty.</exception>
        public static string RedactSecret(string text, string secret)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (string.IsNullOrEmpty(secret))
            {
                throw new ArgumentException("The secret must not be empty.", nameof(secret));
            }

            return text.Replace(secret, "*****", StringComparison.Ordinal);
        }

        private static bool IsSecretKey(string key)
        {
            string trimmed = key.Trim();
            for (int i = 0; i < SecretKeys.Length; i++)
            {
                if (string.Equals(trimmed, SecretKeys[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string RedactKeyValuePairs(string text)
        {
            List<string> segments = SplitSegments(text);
            StringBuilder builder = new StringBuilder(text.Length);
            bool skippingSecret = false;
            for (int i = 0; i < segments.Count; i++)
            {
                string segment = segments[i];
                int equals = segment.IndexOf('=');
                string key = equals > 0 ? segment.Substring(0, equals).Trim() : string.Empty;
                if (EqualsFound(equals) && IsSecretKey(key))
                {
                    AppendSegment(builder, i, key + "=*****");
                    skippingSecret = true;
                }
                else if (skippingSecret)
                {
                    if (EqualsFound(equals) && KnownKeys.Contains(key))
                    {
                        skippingSecret = false;
                        AppendSegment(builder, i, segment);
                    }
                }
                else
                {
                    AppendSegment(builder, i, segment);
                }
            }

            return builder.ToString();
        }

        private static bool EqualsFound(int equals)
        {
            return equals > 0;
        }

        private static void AppendSegment(StringBuilder builder, int index, string value)
        {
            if (index > 0)
            {
                builder.Append(';');
            }

            builder.Append(value);
        }

        private static List<string> SplitSegments(string text)
        {
            List<string> segments = new List<string>();
            StringBuilder current = new StringBuilder();
            char quote = '\0';
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quote != '\0')
                {
                    current.Append(c);
                    if (c == quote)
                    {
                        quote = '\0';
                    }
                }
                else if (c == '"' || c == '\'')
                {
                    quote = c;
                    current.Append(c);
                }
                else if (c == ';')
                {
                    segments.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            segments.Add(current.ToString());
            return segments;
        }

        private static string RedactUriPassword(string text)
        {
            int scheme = text.IndexOf("://", StringComparison.Ordinal);
            if (scheme < 0)
            {
                return text;
            }

            int authorityStart = scheme + 3;
            int authorityEnd = text.IndexOf('/', authorityStart);
            int searchEnd = authorityEnd < 0 ? text.Length : authorityEnd;
            int at = text.LastIndexOf('@', searchEnd - 1);
            if (at < authorityStart || at >= searchEnd)
            {
                return text;
            }

            int colon = text.IndexOf(':', authorityStart);
            if (colon < 0 || colon > at)
            {
                return text;
            }

            return text.Substring(0, colon + 1) + "*****" + text.Substring(at);
        }
    }
}

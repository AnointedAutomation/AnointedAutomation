// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>Masks secrets in connection strings, data source names (DSNs) and error text.</summary>
    public static class ConnectionStringRedactor
    {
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
            string[] parts = text.Split(';');
            StringBuilder builder = new StringBuilder(text.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(';');
                }

                string part = parts[i];
                int equals = part.IndexOf('=');
                if (equals > 0 && IsSecretKey(part.Substring(0, equals)))
                {
                    builder.Append(part.Substring(0, equals));
                    builder.Append("=*****");
                }
                else
                {
                    builder.Append(part);
                }
            }

            return builder.ToString();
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
            int at = text.IndexOf('@', authorityStart);
            if (at < 0 || at >= searchEnd)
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

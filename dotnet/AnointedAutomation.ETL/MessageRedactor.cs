// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.RegularExpressions;

namespace AnointedAutomation.ETL
{
    /// <summary>Masks passwords and secret-valued keys in error and log text.</summary>
    internal static class MessageRedactor
    {
        private static readonly Regex SecretPattern = new Regex(
            "(?i)\\b(password|pwd|secret|token|api[_-]?key)\\b\\s*[=:]\\s*([^\\s,;\"']+)",
            RegexOptions.Compiled);

        /// <summary>Redacts DSN passwords, URI passwords and key-value secrets in text.</summary>
        /// <param name="message">The text to redact.</param>
        /// <returns>The redacted text; empty input returns empty output.</returns>
        public static string Redact(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            string redacted = ConnectionStringRedactor.Redact(message);
            return SecretPattern.Replace(redacted, match => match.Groups[1].Value + "=*****");
        }
    }
}
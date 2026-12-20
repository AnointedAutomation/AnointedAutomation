// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks that a field matches a regular expression compiled with <see cref="RegexOptions.CultureInvariant"/>
    /// and a 100 ms match timeout. A null value passes. A mismatch reports <c>format-mismatch</c>; a timeout is
    /// logged at Warning and reports <c>check-timeout</c>.
    /// </summary>
    public sealed class RegexCheck : IFieldCheck
    {
        private readonly Regex regex;

        /// <summary>
        /// Creates a regex check for one field and compiles the pattern with a 100 ms match timeout.
        /// </summary>
        /// <param name="field">The field to check.</param>
        /// <param name="pattern">The regular expression pattern the value must match.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> or <paramref name="pattern"/> is null.</exception>
        /// <exception cref="RegexParseException">The pattern is not a valid regular expression.</exception>
        public RegexCheck(string field, string pattern)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (pattern == null)
            {
                throw new ArgumentNullException(nameof(pattern));
            }

            Field = field;
            Pattern = pattern;
            regex = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        }

        /// <summary>Gets the field this check applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the regular expression pattern.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Pattern { get; }

        /// <summary>Gets the short name of this check: <c>regex</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId
        {
            get { return "regex"; }
        }

        /// <summary>
        /// Checks one value. Null passes. A value that does not match the pattern reports <c>format-mismatch</c>.
        /// When matching times out, the exception is logged at Warning with the rule id and field and
        /// <c>check-timeout</c> is returned. The value is never logged.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>The failure code, or null when the value passes.</returns>
        public string? Check(string? value)
        {
            if (value == null)
            {
                return null;
            }

            try
            {
                if (regex.IsMatch(value))
                {
                    return null;
                }

                return "format-mismatch";
            }
            catch (RegexMatchTimeoutException ex)
            {
                LogMessage.Warning(
                    "RegexCheck: the format check timed out.",
                    ex,
                    LogProps.Of(("ruleId", RuleId),
                        ("field", Field)));
                return "check-timeout";
            }
        }
    }
}

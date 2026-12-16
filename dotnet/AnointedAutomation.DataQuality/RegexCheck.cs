// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks that a field matches a regular expression. A null value passes. A match timeout is logged and
    /// reported as a check-timeout finding.
    /// </summary>
    public sealed class RegexCheck : IFieldCheck
    {
        /// <summary>Gets the short name of this check: <c>regex</c>.</summary>
        public string Name
        {
            get { return "regex"; }
        }

        /// <summary>Gets the field this check applies to.</summary>
        public string Field { get; }

        /// <summary>Gets the regular expression pattern.</summary>
        public string Pattern { get; }

        /// <summary>Gets the match timeout, or null when the check uses the default timeout.</summary>
        public TimeSpan? MatchTimeout { get; }

        /// <summary>
        /// Creates a regex check for one field.
        /// </summary>
        /// <param name="field">The field to check.</param>
        /// <param name="pattern">The regular expression pattern the value must match.</param>
        /// <param name="matchTimeout">The maximum time the regex engine may spend on one match, or null for the default.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> or <paramref name="pattern"/> is null.</exception>
        public RegexCheck(string field, string pattern, TimeSpan? matchTimeout = null)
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
            MatchTimeout = matchTimeout;
        }

        /// <summary>
        /// Checks one value. Null passes. A value that does not match the pattern reports a finding. When matching
        /// times out, the exception is logged at Warning and a check-timeout finding is returned.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>A finding when the value fails the check or the match times out, or null when it passes.</returns>
        public QualityFinding? Check(string? value)
        {
            if (value == null)
            {
                return null;
            }

            try
            {
                bool matched = MatchTimeout.HasValue
                    ? Regex.IsMatch(value, Pattern, RegexOptions.None, MatchTimeout.Value)
                    : Regex.IsMatch(value, Pattern);

                if (matched)
                {
                    return null;
                }

                return new QualityFinding(Name, Field, "pattern-mismatch", string.Format("Field '{0}' value '{1}' does not match '{2}'.", Field, value, Pattern), QualitySeverity.Error);
            }
            catch (RegexMatchTimeoutException exception)
            {
                LogMessage.Warning(string.Format("Regex check on field '{0}' with pattern '{1}' timed out after {2} ms.", Field, Pattern, MatchTimeout.GetValueOrDefault().TotalMilliseconds), exception);
                return new QualityFinding(Name, Field, "check-timeout", string.Format("Field '{0}' regex check timed out.", Field), QualitySeverity.CheckTimeout);
            }
        }
    }
}

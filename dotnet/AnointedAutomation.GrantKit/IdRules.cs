// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.RegularExpressions;

namespace AnointedAutomation.GrantKit
{
    /// <summary>
    /// The one id shape the kit accepts: a lower-case letter or digit first, then up to 63 lower-case letters, digits
    /// or hyphens.
    /// </summary>
    internal static class IdRules
    {

        /// <summary>
        /// The same shape as it appears in error messages. It keeps the <c>$</c> anchor of the #872 spec, because
        /// a <c>\z</c> shown in a message would confuse the reader.
        /// </summary>
        internal const string DisplayPattern = "^[a-z0-9][a-z0-9-]{0,63}$";
        /// <summary>The pattern every answer, template, section and field id must match.</summary>
        internal const string Pattern = "^[a-z0-9][a-z0-9-]{0,63}\\z";

        private static readonly Regex IdPattern = new Regex(Pattern, RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(1));

        /// <summary>Tells whether a value is a valid id.</summary>
        /// <param name="value">The value to test. Not null.</param>
        /// <returns>True when the value matches <see cref="Pattern"/>.</returns>
        internal static bool IsValid(string value)
        {
            return IdPattern.IsMatch(value);
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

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

        /// <summary>Tells whether a value is a valid id.</summary>
        /// <param name="input">The input to test. Not null.</param>
        /// <returns>True when the input matches the complete id format.</returns>
        internal static bool IsValid(string input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (input.Length == 0 || input.Length > 64 || input[0] == '-')
            {
                return false;
            }
            return !input.AsSpan().ContainsAnyExcept("abcdefghijklmnopqrstuvwxyz0123456789-");
        }

        internal static void Require(string input, string label, string parameterName)
        {
            if (input == null)
            {
                throw new ArgumentNullException(parameterName);
            }
            if (!IsValid(input))
            {
                throw new ArgumentException(label + " id '" + input + "' must match " + DisplayPattern + ".");
            }
        }
    }
}

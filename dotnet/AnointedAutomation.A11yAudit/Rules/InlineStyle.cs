// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>
    /// Reads the one style source a static audit has: the <c>style</c> attribute. No CSS engine runs, so a rule reads
    /// only what the element itself declares; a stylesheet is invisible to the kit and the README says so.
    /// </summary>
    internal static class InlineStyle
    {
        /// <summary>Parses a style attribute into its declarations.</summary>
        /// <param name="style">The attribute value, or null when the element has none.</param>
        /// <returns>The declarations, keyed by lower-case property name; the last value of a repeated property wins.</returns>
        internal static IReadOnlyDictionary<string, string> Parse(string? style)
        {
            Dictionary<string, string> declarations = new Dictionary<string, string>(StringComparer.Ordinal);
            if (style == null || style.Trim().Length == 0)
            {
                return declarations;
            }

            string[] parts = style.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                int colon = part.IndexOf(':');
                if (colon < 1)
                {
                    continue;
                }

                string name = part.Substring(0, colon).Trim().ToLowerInvariant();
                string value = part.Substring(colon + 1).Trim();
                if (name.Length == 0 || value.Length == 0)
                {
                    continue;
                }

                declarations[name] = value;
            }

            return declarations;
        }

        /// <summary>Reads one declaration of a style attribute.</summary>
        /// <param name="style">The attribute value, or null.</param>
        /// <param name="property">The lower-case property name, for example <c>width</c>.</param>
        /// <returns>The value, or null when the element does not declare it.</returns>
        /// <exception cref="ArgumentException"><paramref name="property"/> is null or blank.</exception>
        internal static string? Value(string? style, string property)
        {
            if (string.IsNullOrWhiteSpace(property))
            {
                throw new ArgumentException("A style lookup needs a property name.", nameof(property));
            }

            IReadOnlyDictionary<string, string> declarations = Parse(style);
            string? value;
            if (!declarations.TryGetValue(property, out value))
            {
                return null;
            }

            return value;
        }

        /// <summary>Reads a pixel length, the only length a static audit can turn into a number.</summary>
        /// <param name="value">The declaration value, for example <c>24px</c>.</param>
        /// <returns>The length in pixels, or null when the value is not an integer pixel length.</returns>
        internal static int? PixelValue(string? value)
        {
            if (value == null)
            {
                return null;
            }

            string trimmed = value.Trim();
            if (trimmed.Length < 3 || !trimmed.EndsWith("px", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string number = trimmed.Substring(0, trimmed.Length - 2).Trim();
            int pixels;
            if (!int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out pixels))
            {
                return null;
            }

            return pixels;
        }

        /// <summary>Tells whether a declaration value carries a length in a unit other than pixels.</summary>
        /// <param name="value">The declaration value, or null.</param>
        /// <returns>True when the value is a length that is not an integer pixel length.</returns>
        internal static bool HasOtherUnit(string? value)
        {
            if (value == null)
            {
                return false;
            }

            string trimmed = value.Trim();
            if (trimmed.Length == 0 || PixelValue(trimmed) != null)
            {
                return false;
            }

            char last = trimmed[trimmed.Length - 1];
            return char.IsLetter(last) || last == '%';
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.Versioning
{
    /// <summary>
    /// Parses strict SemVer 2.0.0 text and validates identifier lists. Kept separate from
    /// <see cref="SemanticVersion"/> so the value type stays a thin value object.
    /// </summary>
    internal static class SemanticVersionParser
    {
        internal static string[] CopyAndValidateBuild(IReadOnlyList<string> identifiers)
        {
            string[] copy = new string[identifiers.Count];
            for (int index = 0; index < identifiers.Count; index++)
            {
                string identifier = identifiers[index] ?? throw new ArgumentException("The build metadata identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(identifiers));
                if (identifier.Length == 0)
                {
                    throw new ArgumentException("The build metadata identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is empty.", nameof(identifiers));
                }

                if (!IsValidIdentifier(identifier))
                {
                    throw new ArgumentException("The build metadata identifier '" + identifier + "' contains an invalid character.", nameof(identifiers));
                }

                copy[index] = identifier;
            }

            return copy;
        }

        internal static string[] CopyAndValidatePrerelease(IReadOnlyList<string> identifiers)
        {
            string[] copy = new string[identifiers.Count];
            for (int index = 0; index < identifiers.Count; index++)
            {
                string identifier = identifiers[index] ?? throw new ArgumentException("The prerelease identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(identifiers));
                if (identifier.Length == 0)
                {
                    throw new ArgumentException("The prerelease identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is empty.", nameof(identifiers));
                }

                if (!IsValidIdentifier(identifier))
                {
                    throw new ArgumentException("The prerelease identifier '" + identifier + "' contains an invalid character.", nameof(identifiers));
                }

                if (IsDigitsOnly(identifier) && HasLeadingZero(identifier))
                {
                    throw new ArgumentException("The numeric prerelease identifier '" + identifier + "' must not have a leading zero.", nameof(identifiers));
                }

                copy[index] = identifier;
            }

            return copy;
        }

        internal static bool IsDigitsOnly(string value)
        {
            if (value.Length == 0)
            {
                return false;
            }

            for (int index = 0; index < value.Length; index++)
            {
                if (!IsDigit(value[index]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Parses a strict SemVer 2.0.0 string.
        /// </summary>
        /// <param name="text">The version text to parse.</param>
        /// <returns>The parsed semantic version.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
        /// <exception cref="FormatException">Thrown when <paramref name="text"/> is not a valid SemVer 2.0.0 value.</exception>
        internal static SemanticVersion Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text), "The version text is required.");
            }

            bool parsed = TryParseCore(text, out SemanticVersion? version, out int errorPosition, out string errorReason);
            if (!parsed)
            {
                throw new FormatException("Invalid semantic version at position " + errorPosition.ToString(CultureInfo.InvariantCulture) + ": " + errorReason + " Value: '" + text + "'.");
            }

            return version!;
        }

        /// <summary>
        /// Tries to parse a strict SemVer 2.0.0 string.
        /// </summary>
        /// <param name="text">The version text to parse.</param>
        /// <param name="version">The parsed version when parsing succeeds; otherwise null.</param>
        /// <returns>True when parsing succeeds; otherwise false.</returns>
        internal static bool TryParse(string text, out SemanticVersion? version)
        {
            if (text == null)
            {
                version = null;
                return false;
            }

            return TryParseCore(text, out version, out _, out _);
        }

        internal static bool TryParseBuildIdentifiers(string text, ref int index, List<string> identifiers, out int errorPosition, out string errorReason)
        {
            errorPosition = index;
            errorReason = string.Empty;

            if (index >= text.Length || text[index] != '+')
            {
                return true;
            }

            index++;
            return TryParseDotSeparatedIdentifiers(
                text,
                ref index,
                identifiers,
                new[] { "Expected a build metadata identifier.", "a build metadata identifier", "Expected a build metadata identifier after '.'." },
                false,
                out errorPosition,
                out errorReason);
        }

        internal static bool TryParseCore(string text, out SemanticVersion? version, out int errorPosition, out string errorReason)
        {
            version = null;
            errorPosition = 0;
            errorReason = string.Empty;

            if (text.Length == 0)
            {
                errorReason = "The version text is empty.";
                return false;
            }

            int index = 0;
            if (!TryParseMajorMinorPatch(text, ref index, out ulong major, out ulong minor, out ulong patch, out errorPosition, out errorReason))
            {
                return false;
            }

            List<string> prereleaseList = [];
            if (!TryParsePrereleaseIdentifiers(text, ref index, prereleaseList, out errorPosition, out errorReason))
            {
                return false;
            }

            List<string> buildList = [];
            if (!TryParseBuildIdentifiers(text, ref index, buildList, out errorPosition, out errorReason))
            {
                return false;
            }

            if (index != text.Length)
            {
                errorPosition = index;
                errorReason = "Unexpected character '" + text[index].ToString() + "'.";
                return false;
            }

            version = new SemanticVersion(major, minor, patch, [.. prereleaseList], [.. buildList]);
            return true;
        }

        internal static bool TryParsePrereleaseIdentifiers(string text, ref int index, List<string> identifiers, out int errorPosition, out string errorReason)
        {
            errorPosition = index;
            errorReason = string.Empty;

            if (index >= text.Length || text[index] != '-')
            {
                return true;
            }

            index++;
            return TryParseDotSeparatedIdentifiers(
                text,
                ref index,
                identifiers,
                new[] { "Expected a prerelease identifier.", "a prerelease identifier", "Expected a prerelease identifier after '.'." },
                true,
                out errorPosition,
                out errorReason);
        }

        private static bool HasLeadingZero(string value)
        {
            return value.Length > 1 && value[0] == '0';
        }

        private static bool IsDigit(char value)
        {
            return value >= '0' && value <= '9';
        }

        private static bool IsIdentifierChar(char value)
        {
            if (value >= '0' && value <= '9')
            {
                return true;
            }

            if (value >= 'A' && value <= 'Z')
            {
                return true;
            }

            if (value >= 'a' && value <= 'z')
            {
                return true;
            }

            if (value == '-')
            {
                return true;
            }

            return false;
        }

        private static bool IsValidIdentifier(string value)
        {
            for (int index = 0; index < value.Length; index++)
            {
                if (!IsIdentifierChar(value[index]))
                {
                    return false;
                }
            }

            return value.Length > 0;
        }

        private static bool ReadDot(string text, ref int index, string reason, out int errorPosition, out string errorReason)
        {
            errorPosition = index;
            errorReason = string.Empty;

            if (index >= text.Length || text[index] != '.')
            {
                errorPosition = index;
                errorReason = reason;
                return false;
            }

            index++;
            return true;
        }

        private static bool TryParseDotSeparatedIdentifiers(string text, ref int index, List<string> identifiers, string[] messages, bool disallowLeadingZero, out int errorPosition, out string errorReason)
        {
            errorPosition = index;
            errorReason = string.Empty;

            if (index >= text.Length)
            {
                errorReason = messages[0];
                return false;
            }

            while (true)
            {
                if (!TryReadIdentifier(text, ref index, out string? identifier, out errorPosition, out errorReason, messages))
                {
                    return false;
                }

                if (disallowLeadingZero && IsDigitsOnly(identifier!) && HasLeadingZero(identifier!))
                {
                    errorPosition = index;
                    errorReason = "A numeric prerelease identifier must not have a leading zero.";
                    return false;
                }

                identifiers.Add(identifier!);

                if (index < text.Length && text[index] == '.')
                {
                    index++;
                    if (index >= text.Length)
                    {
                        errorPosition = index;
                        errorReason = messages[2];
                        return false;
                    }

                    continue;
                }

                break;
            }

            return true;
        }

        private static bool TryParseMajorMinorPatch(string text, ref int index, out ulong major, out ulong minor, out ulong patch, out int errorPosition, out string errorReason)
        {
            major = 0;
            minor = 0;
            patch = 0;
            errorPosition = index;
            errorReason = string.Empty;

            if (!TryParseNumericCore(text, ref index, out major, out errorPosition, out errorReason))
            {
                return false;
            }

            if (!ReadDot(text, ref index, "Expected '.' after the major version.", out errorPosition, out errorReason))
            {
                return false;
            }

            if (!TryParseNumericCore(text, ref index, out minor, out errorPosition, out errorReason))
            {
                return false;
            }

            if (!ReadDot(text, ref index, "Expected '.' after the minor version.", out errorPosition, out errorReason))
            {
                return false;
            }

            return TryParseNumericCore(text, ref index, out patch, out errorPosition, out errorReason);
        }

        private static bool TryParseNumericCore(string text, ref int index, out ulong value, out int errorPosition, out string errorReason)
        {
            value = 0;
            errorPosition = index;
            errorReason = string.Empty;

            if (index >= text.Length)
            {
                errorReason = "Expected a numeric identifier.";
                return false;
            }

            if (!IsDigit(text[index]))
            {
                errorReason = "Expected a numeric identifier.";
                return false;
            }

            int start = index;
            if (text[index] == '0')
            {
                index++;
                if (index < text.Length && IsDigit(text[index]))
                {
                    errorPosition = start;
                    errorReason = "A numeric core identifier must not have a leading zero.";
                    return false;
                }

                value = 0;
                return true;
            }

            ulong result = 0;
            while (index < text.Length && IsDigit(text[index]))
            {
                int digit = text[index] - '0';
                ulong next = (result * 10UL) + (ulong)digit;
                if (next < result)
                {
                    errorPosition = start;
                    errorReason = "The numeric core identifier is larger than 18446744073709551615.";
                    return false;
                }

                result = next;
                index++;
            }

            value = result;
            return true;
        }

        private static bool TryReadIdentifier(string text, ref int index, out string? identifier, out int errorPosition, out string errorReason, string[] messages)
        {
            identifier = null;
            errorPosition = index;
            errorReason = string.Empty;

            int start = index;
            while (index < text.Length && IsIdentifierChar(text[index]))
            {
                index++;
            }

            if (index == start)
            {
                errorPosition = index;
                if (index >= text.Length)
                {
                    errorReason = messages[0];
                }
                else
                {
                    errorReason = "The character '" + text[index].ToString() + "' is not allowed in " + messages[1] + ".";
                }

                return false;
            }

            identifier = text[start..index];
            return true;
        }
    }
}
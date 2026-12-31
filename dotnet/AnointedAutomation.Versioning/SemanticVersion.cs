// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.Versioning
{
    /// <summary>
    /// A strict Semantic Versioning 2.0.0 value with major, minor, patch, prerelease identifiers, and build metadata.
    /// </summary>
    public sealed class SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
    {
        /// <summary>
        /// Creates a semantic version and validates its identifiers.
        /// </summary>
        /// <param name="major">The major version number.</param>
        /// <param name="minor">The minor version number.</param>
        /// <param name="patch">The patch version number.</param>
        /// <param name="prerelease">The prerelease identifiers in order; empty for a release version.</param>
        /// <param name="build">The build metadata identifiers in order; empty when there is no build metadata.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="prerelease"/> or <paramref name="build"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an identifier is empty or contains a character outside [0-9A-Za-z-], or when a numeric prerelease identifier has a leading zero.</exception>
        public SemanticVersion(ulong major, ulong minor, ulong patch, IReadOnlyList<string> prerelease, IReadOnlyList<string> build)
        {
            if (object.ReferenceEquals(prerelease, null))
            {
                throw new ArgumentNullException(nameof(prerelease), "The prerelease identifiers are required.");
            }

            if (object.ReferenceEquals(build, null))
            {
                throw new ArgumentNullException(nameof(build), "The build metadata identifiers are required.");
            }

            string[] prereleaseCopy = CopyAndValidatePrerelease(prerelease);
            string[] buildCopy = CopyAndValidateBuild(build);

            this.Major = major;
            this.Minor = minor;
            this.Patch = patch;
            this.Prerelease = prereleaseCopy;
            this.Build = buildCopy;
        }

        /// <summary>
        /// Gets the major version number.
        /// </summary>
        public ulong Major { get; }

        /// <summary>
        /// Gets the minor version number.
        /// </summary>
        public ulong Minor { get; }

        /// <summary>
        /// Gets the patch version number.
        /// </summary>
        public ulong Patch { get; }

        /// <summary>
        /// Gets the prerelease identifiers in order.
        /// </summary>
        public IReadOnlyList<string> Prerelease { get; }

        /// <summary>
        /// Gets the build metadata identifiers in order.
        /// </summary>
        public IReadOnlyList<string> Build { get; }

        /// <summary>
        /// Gets a value indicating whether this version has prerelease identifiers.
        /// </summary>
        public bool IsPrerelease
        {
            get
            {
                return this.Prerelease.Count > 0;
            }
        }

        /// <summary>
        /// Parses a strict SemVer 2.0.0 string.
        /// </summary>
        /// <param name="text">The version text to parse.</param>
        /// <returns>The parsed semantic version.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
        /// <exception cref="FormatException">Thrown when <paramref name="text"/> is not a valid SemVer 2.0.0 value; the message includes the zero-based character position and the reason.</exception>
        public static SemanticVersion Parse(string text)
        {
            if (object.ReferenceEquals(text, null))
            {
                throw new ArgumentNullException(nameof(text), "The version text is required.");
            }

            SemanticVersion? version;
            int errorPosition;
            string? errorReason;
            bool parsed = TryParseCore(text, out version, out errorPosition, out errorReason);
            if (!parsed)
            {
                string reason = errorReason ?? "The version text is not valid.";
                throw new FormatException("Invalid semantic version at position " + errorPosition.ToString(CultureInfo.InvariantCulture) + ": " + reason + " Value: '" + text + "'.");
            }

            return version!;
        }

        /// <summary>
        /// Tries to parse a strict SemVer 2.0.0 string.
        /// </summary>
        /// <param name="text">The version text to parse.</param>
        /// <param name="version">The parsed version when parsing succeeds; otherwise null.</param>
        /// <returns>True when parsing succeeds; otherwise false.</returns>
        public static bool TryParse(string text, out SemanticVersion? version)
        {
            if (object.ReferenceEquals(text, null))
            {
                version = null;
                return false;
            }

            int errorPosition;
            string? errorReason;
            return TryParseCore(text, out version, out errorPosition, out errorReason);
        }

        /// <summary>
        /// Compares this version to another by SemVer 2.0.0 precedence. Build metadata is ignored.
        /// </summary>
        /// <param name="other">The other version.</param>
        /// <returns>A negative value when this version has lower precedence, zero when precedence is equal, or a positive value when this version has higher precedence.</returns>
        public int CompareTo(SemanticVersion? other)
        {
            if (object.ReferenceEquals(other, null))
            {
                return 1;
            }

            if (this.Major < other.Major)
            {
                return -1;
            }

            if (this.Major > other.Major)
            {
                return 1;
            }

            if (this.Minor < other.Minor)
            {
                return -1;
            }

            if (this.Minor > other.Minor)
            {
                return 1;
            }

            if (this.Patch < other.Patch)
            {
                return -1;
            }

            if (this.Patch > other.Patch)
            {
                return 1;
            }

            bool thisPrerelease = this.Prerelease.Count > 0;
            bool otherPrerelease = other.Prerelease.Count > 0;
            if (!thisPrerelease && !otherPrerelease)
            {
                return 0;
            }

            if (!thisPrerelease)
            {
                return 1;
            }

            if (!otherPrerelease)
            {
                return -1;
            }

            int thisCount = this.Prerelease.Count;
            int otherCount = other.Prerelease.Count;
            int count = thisCount;
            if (otherCount < count)
            {
                count = otherCount;
            }

            for (int index = 0; index < count; index++)
            {
                string thisIdentifier = this.Prerelease[index];
                string otherIdentifier = other.Prerelease[index];
                int identifierComparison = ComparePrereleaseIdentifier(thisIdentifier, otherIdentifier);
                if (identifierComparison != 0)
                {
                    return identifierComparison;
                }
            }

            if (thisCount < otherCount)
            {
                return -1;
            }

            if (thisCount > otherCount)
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// Determines whether this version is identical to another version, including build metadata.
        /// </summary>
        /// <param name="other">The other version.</param>
        /// <returns>True when the versions are identical; otherwise false.</returns>
        public bool Equals(SemanticVersion? other)
        {
            if (object.ReferenceEquals(other, null))
            {
                return false;
            }

            if (object.ReferenceEquals(this, other))
            {
                return true;
            }

            if (this.Major != other.Major)
            {
                return false;
            }

            if (this.Minor != other.Minor)
            {
                return false;
            }

            if (this.Patch != other.Patch)
            {
                return false;
            }

            if (!StringListEquals(this.Prerelease, other.Prerelease))
            {
                return false;
            }

            if (!StringListEquals(this.Build, other.Build))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Determines whether this version is identical to another object, including build metadata.
        /// </summary>
        /// <param name="obj">The other object.</param>
        /// <returns>True when the object is an identical semantic version; otherwise false.</returns>
        public override bool Equals(object? obj)
        {
            if (object.ReferenceEquals(obj, null))
            {
                return false;
            }

            if (!object.ReferenceEquals(obj.GetType(), typeof(SemanticVersion)))
            {
                return false;
            }

            return this.Equals((SemanticVersion)obj);
        }

        /// <summary>
        /// Returns a hash code for the full version identity, including build metadata.
        /// </summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode()
        {
            HashCode hashCode = new HashCode();
            hashCode.Add(this.Major);
            hashCode.Add(this.Minor);
            hashCode.Add(this.Patch);
            hashCode.Add(this.Prerelease.Count);
            for (int index = 0; index < this.Prerelease.Count; index++)
            {
                hashCode.Add(this.Prerelease[index], StringComparer.Ordinal);
            }

            hashCode.Add(this.Build.Count);
            for (int index = 0; index < this.Build.Count; index++)
            {
                hashCode.Add(this.Build[index], StringComparer.Ordinal);
            }

            return hashCode.ToHashCode();
        }

        /// <summary>
        /// Formats the version as a SemVer 2.0.0 string.
        /// </summary>
        /// <returns>The formatted version string.</returns>
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(this.Major.ToString(CultureInfo.InvariantCulture));
            builder.Append('.');
            builder.Append(this.Minor.ToString(CultureInfo.InvariantCulture));
            builder.Append('.');
            builder.Append(this.Patch.ToString(CultureInfo.InvariantCulture));

            if (this.Prerelease.Count > 0)
            {
                builder.Append('-');
                for (int index = 0; index < this.Prerelease.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append('.');
                    }

                    builder.Append(this.Prerelease[index]);
                }
            }

            if (this.Build.Count > 0)
            {
                builder.Append('+');
                for (int index = 0; index < this.Build.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append('.');
                    }

                    builder.Append(this.Build[index]);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Determines whether two versions have equal precedence. Build metadata is ignored.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when precedence is equal; otherwise false.</returns>
        public static bool operator ==(SemanticVersion? left, SemanticVersion? right)
        {
            if (object.ReferenceEquals(left, right))
            {
                return true;
            }

            if (object.ReferenceEquals(left, null))
            {
                return false;
            }

            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two versions do not have equal identity. Build metadata is considered.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when the versions are not identical; otherwise false.</returns>
        public static bool operator !=(SemanticVersion? left, SemanticVersion? right)
        {
            return !(left == right);
        }

        /// <summary>
        /// Determines whether the left version has lower precedence than the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has lower precedence; otherwise false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="left"/> or <paramref name="right"/> is null.</exception>
        public static bool operator <(SemanticVersion left, SemanticVersion right)
        {
            if (object.ReferenceEquals(left, null))
            {
                throw new ArgumentNullException(nameof(left), "The left version is required.");
            }

            if (object.ReferenceEquals(right, null))
            {
                throw new ArgumentNullException(nameof(right), "The right version is required.");
            }

            return left.CompareTo(right) < 0;
        }

        /// <summary>
        /// Determines whether the left version has higher precedence than the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has higher precedence; otherwise false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="left"/> or <paramref name="right"/> is null.</exception>
        public static bool operator >(SemanticVersion left, SemanticVersion right)
        {
            if (object.ReferenceEquals(left, null))
            {
                throw new ArgumentNullException(nameof(left), "The left version is required.");
            }

            if (object.ReferenceEquals(right, null))
            {
                throw new ArgumentNullException(nameof(right), "The right version is required.");
            }

            return left.CompareTo(right) > 0;
        }

        /// <summary>
        /// Determines whether the left version has lower or equal precedence compared to the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has lower or equal precedence; otherwise false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="left"/> or <paramref name="right"/> is null.</exception>
        public static bool operator <=(SemanticVersion left, SemanticVersion right)
        {
            if (object.ReferenceEquals(left, null))
            {
                throw new ArgumentNullException(nameof(left), "The left version is required.");
            }

            if (object.ReferenceEquals(right, null))
            {
                throw new ArgumentNullException(nameof(right), "The right version is required.");
            }

            return left.CompareTo(right) <= 0;
        }

        /// <summary>
        /// Determines whether the left version has higher or equal precedence compared to the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has higher or equal precedence; otherwise false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="left"/> or <paramref name="right"/> is null.</exception>
        public static bool operator >=(SemanticVersion left, SemanticVersion right)
        {
            if (object.ReferenceEquals(left, null))
            {
                throw new ArgumentNullException(nameof(left), "The left version is required.");
            }

            if (object.ReferenceEquals(right, null))
            {
                throw new ArgumentNullException(nameof(right), "The right version is required.");
            }

            return left.CompareTo(right) >= 0;
        }

        private static int ComparePrereleaseIdentifier(string left, string right)
        {
            bool leftNumeric = IsDigitsOnly(left);
            bool rightNumeric = IsDigitsOnly(right);

            if (leftNumeric && rightNumeric)
            {
                ulong leftValue = ulong.Parse(left, CultureInfo.InvariantCulture);
                ulong rightValue = ulong.Parse(right, CultureInfo.InvariantCulture);
                if (leftValue < rightValue)
                {
                    return -1;
                }

                if (leftValue > rightValue)
                {
                    return 1;
                }

                return 0;
            }

            if (leftNumeric)
            {
                return -1;
            }

            if (rightNumeric)
            {
                return 1;
            }

            return string.CompareOrdinal(left, right);
        }

        private static bool StringListEquals(IReadOnlyList<string> left, IReadOnlyList<string> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int index = 0; index < left.Count; index++)
            {
                if (!string.Equals(left[index], right[index], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static string[] CopyAndValidatePrerelease(IReadOnlyList<string> identifiers)
        {
            string[] copy = new string[identifiers.Count];
            for (int index = 0; index < identifiers.Count; index++)
            {
                string identifier = identifiers[index];
                if (object.ReferenceEquals(identifier, null))
                {
                    throw new ArgumentException("The prerelease identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(identifiers));
                }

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

        private static string[] CopyAndValidateBuild(IReadOnlyList<string> identifiers)
        {
            string[] copy = new string[identifiers.Count];
            for (int index = 0; index < identifiers.Count; index++)
            {
                string identifier = identifiers[index];
                if (object.ReferenceEquals(identifier, null))
                {
                    throw new ArgumentException("The build metadata identifier at index " + index.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(identifiers));
                }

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

        private static bool TryParseCore(string text, out SemanticVersion? version, out int errorPosition, out string? errorReason)
        {
            version = null;
            errorPosition = 0;
            errorReason = null;

            if (text.Length == 0)
            {
                errorPosition = 0;
                errorReason = "The version text is empty.";
                return false;
            }

            int index = 0;
            ulong major;
            if (!TryParseNumericCore(text, ref index, out major, out errorPosition, out errorReason))
            {
                return false;
            }

            if (index >= text.Length || text[index] != '.')
            {
                errorPosition = index;
                errorReason = "Expected '.' after the major version.";
                return false;
            }

            index++;

            ulong minor;
            if (!TryParseNumericCore(text, ref index, out minor, out errorPosition, out errorReason))
            {
                return false;
            }

            if (index >= text.Length || text[index] != '.')
            {
                errorPosition = index;
                errorReason = "Expected '.' after the minor version.";
                return false;
            }

            index++;

            ulong patch;
            if (!TryParseNumericCore(text, ref index, out patch, out errorPosition, out errorReason))
            {
                return false;
            }

            string[] prerelease = Array.Empty<string>();
            string[] build = Array.Empty<string>();

            if (index < text.Length && text[index] == '-')
            {
                index++;
                List<string> prereleaseList = new List<string>();
                if (!TryParsePrereleaseIdentifiers(text, ref index, prereleaseList, out errorPosition, out errorReason))
                {
                    return false;
                }

                prerelease = prereleaseList.ToArray();
            }

            if (index < text.Length && text[index] == '+')
            {
                index++;
                List<string> buildList = new List<string>();
                if (!TryParseBuildIdentifiers(text, ref index, buildList, out errorPosition, out errorReason))
                {
                    return false;
                }

                build = buildList.ToArray();
            }

            if (index != text.Length)
            {
                errorPosition = index;
                errorReason = "Unexpected character '" + text[index].ToString() + "'.";
                return false;
            }

            version = new SemanticVersion(major, minor, patch, prerelease, build);
            return true;
        }

        private static bool TryParseNumericCore(string text, ref int index, out ulong value, out int errorPosition, out string? errorReason)
        {
            value = 0;
            errorPosition = index;
            errorReason = null;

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

        private static bool TryParsePrereleaseIdentifiers(string text, ref int index, List<string> identifiers, out int errorPosition, out string? errorReason)
        {
            errorPosition = index;
            errorReason = null;

            if (index >= text.Length)
            {
                errorReason = "Expected a prerelease identifier.";
                return false;
            }

            while (true)
            {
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
                        errorReason = "Expected a prerelease identifier.";
                    }
                    else
                    {
                        errorReason = "The character '" + text[index].ToString() + "' is not allowed in a prerelease identifier.";
                    }

                    return false;
                }

                string identifier = text.Substring(start, index - start);
                if (IsDigitsOnly(identifier) && HasLeadingZero(identifier))
                {
                    errorPosition = start;
                    errorReason = "A numeric prerelease identifier must not have a leading zero.";
                    return false;
                }

                identifiers.Add(identifier);

                if (index < text.Length && text[index] == '.')
                {
                    index++;
                    if (index >= text.Length)
                    {
                        errorPosition = index;
                        errorReason = "Expected a prerelease identifier after '.'.";
                        return false;
                    }

                    continue;
                }

                break;
            }

            return true;
        }

        private static bool TryParseBuildIdentifiers(string text, ref int index, List<string> identifiers, out int errorPosition, out string? errorReason)
        {
            errorPosition = index;
            errorReason = null;

            if (index >= text.Length)
            {
                errorReason = "Expected a build metadata identifier.";
                return false;
            }

            while (true)
            {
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
                        errorReason = "Expected a build metadata identifier.";
                    }
                    else
                    {
                        errorReason = "The character '" + text[index].ToString() + "' is not allowed in a build metadata identifier.";
                    }

                    return false;
                }

                string identifier = text.Substring(start, index - start);
                identifiers.Add(identifier);

                if (index < text.Length && text[index] == '.')
                {
                    index++;
                    if (index >= text.Length)
                    {
                        errorPosition = index;
                        errorReason = "Expected a build metadata identifier after '.'.";
                        return false;
                    }

                    continue;
                }

                break;
            }

            return true;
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

        private static bool IsDigitsOnly(string value)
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

        private static bool HasLeadingZero(string value)
        {
            return value.Length > 1 && value[0] == '0';
        }

        private static bool IsDigit(char value)
        {
            return value >= '0' && value <= '9';
        }
    }
}

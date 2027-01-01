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
            if (prerelease == null)
            {
                throw new ArgumentNullException(nameof(prerelease), "The prerelease identifiers are required.");
            }

            if (build == null)
            {
                throw new ArgumentNullException(nameof(build), "The build metadata identifiers are required.");
            }

            string[] prereleaseCopy = SemanticVersionParser.CopyAndValidatePrerelease(prerelease);
            string[] buildCopy = SemanticVersionParser.CopyAndValidateBuild(build);

            this.Major = major;
            this.Minor = minor;
            this.Patch = patch;
            this.Prerelease = prereleaseCopy;
            this.Build = buildCopy;
        }

        /// <summary>
        /// Gets the build metadata identifiers in order; empty when there is no build metadata.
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

            return CompareCore(this, other);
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
            HashCode hashCode = new();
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
        /// Determines whether the left version has higher precedence than the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has higher precedence; otherwise false.</returns>
        public static bool operator >(SemanticVersion? left, SemanticVersion? right)
        {
            return Compare(left, right) > 0;
        }

        /// <summary>
        /// Determines whether the left version has higher or equal precedence compared to the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has higher or equal precedence; otherwise false.</returns>
        public static bool operator >=(SemanticVersion? left, SemanticVersion? right)
        {
            return Compare(left, right) >= 0;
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
        public static bool operator <(SemanticVersion? left, SemanticVersion? right)
        {
            return Compare(left, right) < 0;
        }

        /// <summary>
        /// Determines whether the left version has lower or equal precedence compared to the right version.
        /// </summary>
        /// <param name="left">The left version.</param>
        /// <param name="right">The right version.</param>
        /// <returns>True when left has lower or equal precedence; otherwise false.</returns>
        public static bool operator <=(SemanticVersion? left, SemanticVersion? right)
        {
            return Compare(left, right) <= 0;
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
            return SemanticVersionParser.Parse(text);
        }

        /// <summary>
        /// Formats the version as a SemVer 2.0.0 string.
        /// </summary>
        /// <returns>The formatted version string.</returns>
        public override string ToString()
        {
            StringBuilder builder = new();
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
        /// Tries to parse a strict SemVer 2.0.0 string.
        /// </summary>
        /// <param name="text">The version text to parse.</param>
        /// <param name="version">The parsed version when parsing succeeds; otherwise null.</param>
        /// <returns>True when parsing succeeds; otherwise false.</returns>
        public static bool TryParse(string text, out SemanticVersion? version)
        {
            return SemanticVersionParser.TryParse(text, out version);
        }

        private static int Compare(SemanticVersion? left, SemanticVersion? right)
        {
            if (object.ReferenceEquals(left, null))
            {
                return object.ReferenceEquals(right, null) ? 0 : -1;
            }

            if (object.ReferenceEquals(right, null))
            {
                return 1;
            }

            return left.CompareTo(right);
        }

        private static int CompareCore(SemanticVersion left, SemanticVersion right)
        {
            int majorComparison = CompareNumbers(left.Major, right.Major);
            if (majorComparison != 0)
            {
                return majorComparison;
            }

            int minorComparison = CompareNumbers(left.Minor, right.Minor);
            if (minorComparison != 0)
            {
                return minorComparison;
            }

            int patchComparison = CompareNumbers(left.Patch, right.Patch);
            if (patchComparison != 0)
            {
                return patchComparison;
            }

            return ComparePrerelease(left.Prerelease, right.Prerelease);
        }

        private static int CompareNumbers(ulong left, ulong right)
        {
            if (left < right)
            {
                return -1;
            }

            if (left > right)
            {
                return 1;
            }

            return 0;
        }

        private static int ComparePrerelease(IReadOnlyList<string> thisPrerelease, IReadOnlyList<string> otherPrerelease)
        {
            bool thisPrereleaseFlag = thisPrerelease.Count > 0;
            bool otherPrereleaseFlag = otherPrerelease.Count > 0;
            if (!thisPrereleaseFlag && !otherPrereleaseFlag)
            {
                return 0;
            }

            if (!thisPrereleaseFlag)
            {
                return 1;
            }

            if (!otherPrereleaseFlag)
            {
                return -1;
            }

            int thisCount = thisPrerelease.Count;
            int otherCount = otherPrerelease.Count;
            int count = thisCount;
            if (otherCount < count)
            {
                count = otherCount;
            }

            for (int index = 0; index < count; index++)
            {
                string thisIdentifier = thisPrerelease[index];
                string otherIdentifier = otherPrerelease[index];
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

        private static int ComparePrereleaseIdentifier(string left, string right)
        {
            bool leftNumeric = SemanticVersionParser.IsDigitsOnly(left);
            bool rightNumeric = SemanticVersionParser.IsDigitsOnly(right);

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
    }
}
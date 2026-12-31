// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Versioning
{
    /// <summary>
    /// An explicit semantic version range with inclusive or exclusive bounds and an explicit prerelease rule.
    /// </summary>
    public sealed class VersionRange
    {
        /// <summary>
        /// Creates a version range.
        /// </summary>
        /// <param name="lower">The lower bound, or null when there is no lower bound.</param>
        /// <param name="lowerInclusive">True when the lower bound is inclusive; ignored when <paramref name="lower"/> is null.</param>
        /// <param name="upper">The upper bound, or null when there is no upper bound.</param>
        /// <param name="upperInclusive">True when the upper bound is inclusive; ignored when <paramref name="upper"/> is null.</param>
        /// <param name="includePrerelease">True when prerelease versions may be contained by the range; false when any prerelease version is outside the range.</param>
        /// <exception cref="ArgumentException">Thrown when the range is inverted, or when equal bounds make the range empty.</exception>
        public VersionRange(SemanticVersion? lower, bool lowerInclusive, SemanticVersion? upper, bool upperInclusive, bool includePrerelease)
        {
            if (lower != null && upper != null)
            {
                int comparison = lower.CompareTo(upper);
                if (comparison > 0)
                {
                    throw new ArgumentException("The version range is inverted: lower bound '" + lower.ToString() + "' is greater than upper bound '" + upper.ToString() + "'.", nameof(lower));
                }

                if (comparison == 0 && (!lowerInclusive || !upperInclusive))
                {
                    throw new ArgumentException("The version range is empty because the bounds are equal ('" + lower.ToString() + "') but at least one bound is exclusive.", nameof(lowerInclusive));
                }
            }

            this.Lower = lower;
            this.LowerInclusive = lower != null && lowerInclusive;
            this.Upper = upper;
            this.UpperInclusive = upper != null && upperInclusive;
            this.IncludePrerelease = includePrerelease;
        }

        /// <summary>
        /// Gets a value indicating whether prerelease versions may be contained by the range.
        /// </summary>
        public bool IncludePrerelease { get; }

        /// <summary>
        /// Gets the lower bound, or null when there is no lower bound.
        /// </summary>
        public SemanticVersion? Lower { get; }

        /// <summary>
        /// Gets a value indicating whether the lower bound is inclusive.
        /// </summary>
        public bool LowerInclusive { get; }

        /// <summary>
        /// Gets the upper bound, or null when there is no upper bound.
        /// </summary>
        public SemanticVersion? Upper { get; }

        /// <summary>
        /// Gets a value indicating whether the upper bound is inclusive.
        /// </summary>
        public bool UpperInclusive { get; }

        /// <summary>
        /// Determines whether a version is inside this range.
        /// </summary>
        /// <param name="version">The version to test.</param>
        /// <returns>True when the version is inside the range; otherwise false.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="version"/> is null.</exception>
        public bool Contains(SemanticVersion version)
        {
            if (version == null)
            {
                throw new ArgumentNullException(nameof(version), "The version is required.");
            }

            if (version.IsPrerelease && !this.IncludePrerelease)
            {
                return false;
            }

            if (!this.IsWithinLower(version))
            {
                return false;
            }

            if (!this.IsWithinUpper(version))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Formats the range using interval notation.
        /// </summary>
        /// <returns>The formatted range.</returns>
        public override string ToString()
        {
            string lowerBracket;
            if (this.Lower == null)
            {
                lowerBracket = "(";
            }
            else if (this.LowerInclusive)
            {
                lowerBracket = "[";
            }
            else
            {
                lowerBracket = "(";
            }

            string upperBracket;
            if (this.Upper == null)
            {
                upperBracket = ")";
            }
            else if (this.UpperInclusive)
            {
                upperBracket = "]";
            }
            else
            {
                upperBracket = ")";
            }

            string lowerText;
            if (this.Lower == null)
            {
                lowerText = "-Infinity";
            }
            else
            {
                lowerText = this.Lower.ToString();
            }

            string upperText;
            if (this.Upper == null)
            {
                upperText = "+Infinity";
            }
            else
            {
                upperText = this.Upper.ToString();
            }

            return lowerBracket + lowerText + ", " + upperText + upperBracket;
        }

        private bool IsWithinLower(SemanticVersion version)
        {
            if (this.Lower == null)
            {
                return true;
            }

            int lowerComparison = version.CompareTo(this.Lower);
            if (lowerComparison < 0)
            {
                return false;
            }

            if (lowerComparison == 0 && !this.LowerInclusive)
            {
                return false;
            }

            return true;
        }

        private bool IsWithinUpper(SemanticVersion version)
        {
            if (this.Upper == null)
            {
                return true;
            }

            int upperComparison = version.CompareTo(this.Upper);
            if (upperComparison > 0)
            {
                return false;
            }

            if (upperComparison == 0 && !this.UpperInclusive)
            {
                return false;
            }

            return true;
        }
    }
}

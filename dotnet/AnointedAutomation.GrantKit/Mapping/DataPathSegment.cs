// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The selector a path segment carries. 0 is <see cref="None"/>, the unset value; every parsed segment carries
    /// <see cref="NoSelector"/> or one of the three real selectors.
    /// </summary>
    public enum SelectorKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The segment has no brackets, so it takes the property itself.</summary>
        NoSelector = 1,

        /// <summary>The segment takes one item of a sequence, by its index.</summary>
        Index = 2,

        /// <summary>The segment takes every item of a sequence.</summary>
        All = 3,

        /// <summary>The segment takes every item of a sequence whose named property reads as the given value.</summary>
        Filter = 4,
    }

    /// <summary>
    /// One segment of a program data path: the property name and, when it has one, the selector that reads into the
    /// property. A filter compares its value with the string form of the item's property in ordinal order, so no
    /// culture changes what a path finds.
    /// </summary>
    public sealed class DataPathSegment
    {
        /// <summary>Creates a segment.</summary>
        /// <param name="Name">The property name, a letter or an underscore then letters, digits, underscores and hyphens. Not null.</param>
        /// <param name="selector">The selector. <see cref="SelectorKind.None"/> is rejected.</param>
        /// <param name="index">The sequence index, for <see cref="SelectorKind.Index"/> only.</param>
        /// <param name="FilterName">The property name a filter compares, for <see cref="SelectorKind.Filter"/> only.</param>
        /// <param name="FilterValue">The value a filter compares against, for <see cref="SelectorKind.Filter"/> only.</param>
        /// <exception cref="ArgumentException">The name is not a name, the selector is unset or unknown, or the selector's own values are missing.</exception>
        public DataPathSegment(string Name, SelectorKind selector, int index, string? FilterName, string? FilterValue)
        {
            if (!DataPath.IsName(Name))
            {
                throw new ArgumentException("A path segment name '" + Name + "' is not a name.", nameof(Name));
            }
            if (selector == SelectorKind.None || !Enum.IsDefined(typeof(SelectorKind), selector))
            {
                throw new ArgumentException("A path segment needs a selector kind.", nameof(selector));
            }
            if (selector == SelectorKind.Index && index < 0)
            {
                throw new ArgumentException(
                    "A path index cannot be negative, not " + index.ToString(CultureInfo.InvariantCulture) + ".",
                    nameof(index));
            }
            if (selector == SelectorKind.Filter)
            {
                if (!DataPath.IsName(FilterName))
                {
                    throw new ArgumentException("A filter name '" + FilterName + "' is not a name.", nameof(FilterName));
                }
                if (FilterValue == null)
                {
                    throw new ArgumentException("A filter needs the value it compares against.", nameof(FilterValue));
                }
            }

            this.Name = Name;
            this.selector = selector;
            this.index = index;
            this.FilterName = FilterName;
            this.FilterValue = FilterValue;
        }

        /// <summary>The property name a filter compares, or null.</summary>
        public string? FilterName { get; }

        /// <summary>The value a filter compares against, or null.</summary>
        public string? FilterValue { get; }

        /// <summary>The sequence index, or 0 when the selector is not <see cref="SelectorKind.Index"/>.</summary>
        public int index { get; }

        /// <summary>The property name.</summary>
        public string Name { get; }

        /// <summary>The selector the segment carries.</summary>
        public SelectorKind selector { get; }

        /// <summary>Writes the canonical text of the segment and its selector.</summary>
        /// <returns>The canonical text.</returns>
        public override string ToString()
        {
            if (selector == SelectorKind.NoSelector)
            {
                return Name;
            }
            if (selector == SelectorKind.Index)
            {
                return Name + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            }
            if (selector == SelectorKind.All)
            {
                return Name + "[*]";
            }
            if (selector == SelectorKind.Filter)
            {
                return Name + "[" + FilterName + "=" + FilterValue + "]";
            }

            throw new InvalidOperationException("The segment '" + Name + "' carries no known selector.");
        }
    }
}

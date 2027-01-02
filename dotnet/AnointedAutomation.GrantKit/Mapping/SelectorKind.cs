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
}

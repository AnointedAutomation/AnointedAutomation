// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The selector a <see cref="DataPathSegment"/> takes from the value its name reached.
    /// <see cref="None"/> is the undetermined value and is never written by a parsed path.
    /// </summary>
    public enum SelectorKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The segment takes the property itself, with no selector.</summary>
        NoSelector = 1,

        /// <summary>The segment takes one item of an array by position.</summary>
        Index = 2,

        /// <summary>The segment takes every item of an array, in document order.</summary>
        All = 3,

        /// <summary>The segment takes every item of an array whose named property has the value.</summary>
        Filter = 4
    }
}

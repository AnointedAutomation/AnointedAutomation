// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Sequences
{

    /// <summary>
    /// The kind of one edit run in a sequence diff.
    /// </summary>
    public enum SequenceEditKind
    {
        /// <summary>No edit kind is set.</summary>
        None = 0,

        /// <summary>The elements are unchanged.</summary>
        Equal,

        /// <summary>The element is present only in the after list.</summary>
        Insert,

        /// <summary>The element is present only in the before list.</summary>
        Delete,
    }
}

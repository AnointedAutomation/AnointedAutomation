// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The kind of a loaded template node.</summary>
    internal enum TemplateNodeKind
    {
        /// <summary>Not determined; no node has this kind.</summary>
        None = 0,

        /// <summary>A mapping of keys to values.</summary>
        Mapping = 1,

        /// <summary>A sequence of values.</summary>
        Sequence = 2,

        /// <summary>One scalar value, or null for an empty or null value.</summary>
        Scalar = 3,
    }
}

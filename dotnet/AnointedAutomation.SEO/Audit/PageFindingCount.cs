// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Audit
{

    /// <summary>One page finding code and how often it appeared.</summary>
    public sealed class PageFindingCount
    {
        /// <summary>Creates a count.</summary>
        /// <param name="code">The finding code.</param>
        /// <param name="count">How many page findings carry it.</param>
        public PageFindingCount(string code, int count)
        {
            Code = code;
            Count = count;
        }

        /// <summary>The finding code.</summary>
        public string Code { get; }

        /// <summary>How many page findings carry it.</summary>
        public int Count { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>One run of text: a start position and a length in the string it came from.</summary>
    internal readonly struct TextSpan
    {
        /// <summary>Creates a span.</summary>
        /// <param name="start">The start position, 0 or more.</param>
        /// <param name="length">The length, 0 or more.</param>
        internal TextSpan(int start, int length)
        {
            this.start = start;
            this.length = length;
        }

        /// <summary>The position just after the span.</summary>
        internal int end
        {
            get
            {
                return start + length;
            }
        }

        /// <summary>The length.</summary>
        internal int length { get; }

        /// <summary>The start position.</summary>
        internal int start { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    internal static class SpanOrdering
    {
        /// <summary>Orders the matches by their start, and by length descending at the same start.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        internal static int CompareMatches(Detection left, Detection right)
        {
            int result = left.start.CompareTo(right.start);
            if (result != 0)
            {
                return result;
            }

            return right.length.CompareTo(left.length);
        }
    }
}

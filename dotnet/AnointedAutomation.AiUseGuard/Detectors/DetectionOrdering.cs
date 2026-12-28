// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    internal static class DetectionOrdering
    {
        /// <summary>Orders two matches by start, then by length from longest to shortest.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        internal static int CompareMatches(Detection left, Detection right)
        {
            if (left.start != right.start)
            {
                return left.start.CompareTo(right.start);
            }
            if (left.length != right.length)
            {
                return right.length.CompareTo(left.length);
            }

            return string.CompareOrdinal(left.DetectorId, right.DetectorId);
        }
    }
}

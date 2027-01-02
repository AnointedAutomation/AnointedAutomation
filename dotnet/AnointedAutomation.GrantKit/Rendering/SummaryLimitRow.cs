// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Rendering
{

    /// <summary>One field with a limit, and how much of the limit its text uses.</summary>
    internal sealed class SummaryLimitRow
    {
        /// <summary>Creates a limit row.</summary>
        internal SummaryLimitRow(string FieldId, int count, int max, LimitUnit unit)
        {
            this.FieldId = FieldId;
            this.count = count;
            this.max = max;
            this.unit = unit;
        }

        /// <summary>How much of the limit the text uses, in the limit unit.</summary>
        internal int count { get; }

        /// <summary>The template field id.</summary>
        internal string FieldId { get; }

        /// <summary>The funder's maximum.</summary>
        internal int max { get; }

        /// <summary>Words or characters.</summary>
        internal LimitUnit unit { get; }
    }
}

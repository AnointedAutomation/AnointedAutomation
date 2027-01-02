// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Rendering
{

    /// <summary>One field filled from the bank, and the answer version it used.</summary>
    internal sealed class SummaryAnswerUse
    {
        /// <summary>Creates an answer use row.</summary>
        internal SummaryAnswerUse(string FieldId, string AnswerId, int version)
        {
            this.FieldId = FieldId;
            this.AnswerId = AnswerId;
            this.version = version;
        }

        /// <summary>The bank answer id.</summary>
        internal string AnswerId { get; }

        /// <summary>The template field id.</summary>
        internal string FieldId { get; }

        /// <summary>The answer version used.</summary>
        internal int version { get; }
    }
}

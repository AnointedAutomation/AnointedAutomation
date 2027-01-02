// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>The outcome of one step: its output state, exact counts and any lookup issues.</summary>
    internal sealed class TransformationStepOutcome
    {
        public TransformationStepOutcome(TableState state, TransformationStepCount count, List<LookupIssue> issues)
        {
            State = state;
            Count = count;
            Issues = issues;
        }

        public TransformationStepCount Count { get; }

        public List<LookupIssue> Issues { get; }

        public TableState State { get; }
    }
}

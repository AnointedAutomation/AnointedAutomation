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

    /// <summary>The inputs of one step execution.</summary>
    internal sealed class StepContext
    {
        public StepContext(
            TransformationStep step,
            int stepIndex,
            TableState input,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            Step = step;
            StepIndex = stepIndex;
            Input = input;
            Tables = tables;
            Options = options;
            Spill = spill;
            CancellationToken = cancellationToken;
        }

        public CancellationToken CancellationToken { get; }

        public TableState Input { get; }

        public TransformationOptions Options { get; }

        public SpillDirectory Spill { get; }

        public TransformationStep Step { get; }

        public int StepIndex { get; }

        public Dictionary<string, TransformationTable> Tables { get; }
    }
}

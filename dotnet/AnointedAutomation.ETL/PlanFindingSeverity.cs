// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>How severe a validation finding is.</summary>
    public enum PlanFindingSeverity
    {
        /// <summary>The severity was not declared.</summary>
        Unknown = 0,
        /// <summary>The plan can run, but the operator must acknowledge the condition.</summary>
        Warning = 1,
        /// <summary>The plan must not run.</summary>
        Error = 2
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>How a reference cycle is treated.</summary>
    public enum ReferenceCyclePolicy
    {
        /// <summary>The policy was not declared.</summary>
        Unknown = 0,
        /// <summary>A reference cycle blocks the plan.</summary>
        Reject = 1,
        /// <summary>A reference cycle is allowed only with explicit staging; the validator never creates DDL.</summary>
        StageDeferred = 2
    }
}

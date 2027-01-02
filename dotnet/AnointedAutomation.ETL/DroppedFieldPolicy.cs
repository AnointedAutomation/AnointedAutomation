// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{
    /// <summary>How a target field with no mapping is treated.</summary>
    public enum DroppedFieldPolicy
    {
        /// <summary>The policy was not declared.</summary>
        Unknown = 0,
        /// <summary>Unmapped target fields block the plan.</summary>
        Error = 1,
        /// <summary>Unmapped target fields are allowed but still reported as warnings.</summary>
        Allow = 2
    }
}

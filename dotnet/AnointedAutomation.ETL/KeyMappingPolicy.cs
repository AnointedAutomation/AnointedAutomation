// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>How the target key is produced.</summary>
    public enum KeyMappingPolicy
    {
        /// <summary>The policy was not declared.</summary>
        Unknown = 0,
        /// <summary>The source key must map to the target key.</summary>
        CopySourceKey = 1,
        /// <summary>The target generates its own key; a source mapping into the target key is an error.</summary>
        TargetGenerated = 2
    }
}

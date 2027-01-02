// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>What a provider does to a referencing row when the referenced row changes.</summary>
    public enum ReferenceAction
    {
        /// <summary>The action was not declared.</summary>
        Unknown = 0,
        /// <summary>Reject the change when dependent rows exist; defer the check to the end of the statement.</summary>
        NoAction = 1,
        /// <summary>Reject the change when dependent rows exist.</summary>
        Restrict = 2,
        /// <summary>Apply the same change to dependent rows.</summary>
        Cascade = 3,
        /// <summary>Set the referencing fields to null.</summary>
        SetNull = 4
    }
}

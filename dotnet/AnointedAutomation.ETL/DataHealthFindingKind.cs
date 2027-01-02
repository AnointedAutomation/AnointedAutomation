// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMigration;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;


namespace AnointedAutomation.ETL
{
    /// <summary>The category of one data health finding.</summary>
    public enum DataHealthFindingKind
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,
        /// <summary>A required field is missing or blank.</summary>
        MissingRequired = 1,
        /// <summary>A value does not match a declared format.</summary>
        FormatMismatch = 2,
        /// <summary>Rows share an exact composite key.</summary>
        ExactDuplicate = 3,
        /// <summary>Two rows are probable duplicates under the Matching score threshold.</summary>
        ProbableDuplicate = 4,
        /// <summary>A reference points to a key that does not exist.</summary>
        OrphanReference = 5,
        /// <summary>A date falls outside the declared range.</summary>
        DateOutlier = 6,
        /// <summary>An amount falls outside the declared range.</summary>
        AmountOutlier = 7
    }

}

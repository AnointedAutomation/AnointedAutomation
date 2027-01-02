// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.ETL
{

    /// <summary>Progress report for a migration run.</summary>
    public sealed class MigrationProgress
    {
        /// <summary>Gets or sets processed row count.</summary>
        public int Processed { get; set; }
        /// <summary>Gets or sets total row count.</summary>
        public int Total { get; set; }
    }
}

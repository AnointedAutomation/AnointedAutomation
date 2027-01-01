// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when a backfill plan was not approved.</summary>
    public sealed class IncrementalBackfillNotApprovedException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalBackfillNotApprovedException(string message) : base(message)
        {
        }
    }

}

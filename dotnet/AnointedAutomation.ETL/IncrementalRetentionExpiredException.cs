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
    /// <summary>Thrown when a source would read before its retained retention boundary.</summary>
    public sealed class IncrementalRetentionExpiredException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Message.</param>
        public IncrementalRetentionExpiredException(string message) : base(message)
        {
        }
    }

}

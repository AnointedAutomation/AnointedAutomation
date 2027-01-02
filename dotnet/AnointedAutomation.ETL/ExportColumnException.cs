// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when an export column map or an export file does not match its declared columns.</summary>
    public sealed class ExportColumnException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong.</param>
        public ExportColumnException(string message)
            : base(message)
        {
        }
    }

}

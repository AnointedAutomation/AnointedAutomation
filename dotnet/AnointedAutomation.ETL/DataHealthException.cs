// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

    /// <summary>Raised when a data health recipe or report run is invalid.</summary>
    public sealed class DataHealthException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Clear message that never contains raw personal values.</param>
        public DataHealthException(string message) : base(message)
        {
        }
    }

}

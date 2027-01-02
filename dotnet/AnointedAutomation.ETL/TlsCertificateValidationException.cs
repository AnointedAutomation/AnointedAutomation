// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace AnointedAutomation.ETL
{

    /// <summary>Thrown when a server certificate fails the trust policy validation.</summary>
    public sealed class TlsCertificateValidationException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        public TlsCertificateValidationException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }
}

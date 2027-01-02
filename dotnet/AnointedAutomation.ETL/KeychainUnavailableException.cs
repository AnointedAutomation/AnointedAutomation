// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>Thrown when an OS keychain or vault provider is not available; resolution fails secure.</summary>
    public sealed class KeychainUnavailableException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        public KeychainUnavailableException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }
}

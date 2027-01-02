// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>Thrown when a credential probe fails, for example on a privilege mismatch.</summary>
    public sealed class CredentialProbeException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        public CredentialProbeException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }

        /// <summary>Creates the exception with an inner cause.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        /// <param name="innerException">The inner cause.</param>
        public CredentialProbeException(string message, Exception innerException)
            : base(message, innerException)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }

            if (innerException == null)
            {
                throw new ArgumentNullException(nameof(innerException));
            }
        }
    }
}

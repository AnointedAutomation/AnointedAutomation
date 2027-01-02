// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The exception thrown when an envelope cannot be encrypted or decrypted. The message names only the
    /// <see cref="Error"/> value.
    /// </summary>
    public sealed class EnvelopeException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EnvelopeException"/> class.
        /// </summary>
        /// <param name="error">The error value.</param>
        public EnvelopeException(EnvelopeError error)
            : base("The envelope could not be processed: " + error.ToString() + ".")
        {
            Error = error;
        }

        /// <summary>
        /// Gets the error value.
        /// </summary>
        public EnvelopeError Error { get; }
    }
}

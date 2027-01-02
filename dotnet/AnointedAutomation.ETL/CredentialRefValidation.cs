// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Shared checks for opaque credential references.</summary>
    internal static class CredentialRefValidation
    {
        /// <summary>Checks that the reference is not null and names the expected provider.</summary>
        /// <param name="credentialRef">The reference to check.</param>
        /// <param name="providerId">The provider id the reference must name.</param>
        /// <exception cref="ArgumentNullException">Thrown when the reference is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the reference names a different provider.</exception>
        internal static void EnsureProvider(CredentialRef credentialRef, string providerId)
        {
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }

            if (!string.Equals(credentialRef.ProviderId, providerId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The credential reference targets provider '" + credentialRef.ProviderId + "', not '" + providerId + "'.");
            }
        }
    }
}

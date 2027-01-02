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
    /// <summary>
    /// Opaque credential reference. Holds only a provider id and a credential key, never secret
    /// material. The secret is resolved by an <see cref="ICredentialProvider"/> at execution time.
    /// The reference is safe to store in a migration plan; it is never logged or embedded in a URI.
    /// </summary>
    public sealed class CredentialRef
    {
        /// <summary>Creates a credential reference for a provider and key.</summary>
        /// <param name="providerId">The id of the credential provider that holds the secret.</param>
        /// <param name="key">The key or name of the secret inside the provider.</param>
        /// <exception cref="ArgumentException">Thrown when either value is empty.</exception>
        public CredentialRef(string providerId, string key)
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                throw new ArgumentException("The credential provider id must not be empty.", nameof(providerId));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The credential key must not be empty.", nameof(key));
            }

            ProviderId = providerId;
            Key = key;
        }

        /// <summary>Gets the key or name of the secret inside the provider. This is not secret material.</summary>
        public string Key { get; }

        /// <summary>Gets the id of the credential provider that holds the secret.</summary>
        public string ProviderId { get; }

        /// <summary>Returns a masked representation; the key is not printed.</summary>
        /// <returns>The masked text.</returns>
        public override string ToString()
        {
            return "*****";
        }
    }
}

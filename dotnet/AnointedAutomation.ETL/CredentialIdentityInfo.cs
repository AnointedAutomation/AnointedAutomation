// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>Identity and privileges reported by an <see cref="ICredentialIdentityInspector"/>.</summary>
    public sealed class CredentialIdentityInfo
    {
        /// <summary>Creates identity information.</summary>
        /// <param name="identity">The identity name reported by the provider; must not be empty.</param>
        /// <param name="canRead">True when the identity can read.</param>
        /// <param name="canWrite">True when the identity can write.</param>
        /// <exception cref="ArgumentException">Thrown when the identity is empty.</exception>
        public CredentialIdentityInfo(string identity, bool canRead, bool canWrite)
        {
            if (string.IsNullOrWhiteSpace(identity))
            {
                throw new ArgumentException("The identity must not be empty.", nameof(identity));
            }

            Identity = identity;
            CanRead = canRead;
            CanWrite = canWrite;
        }

        /// <summary>Gets whether the identity can read.</summary>
        public bool CanRead { get; }

        /// <summary>Gets whether the identity can write.</summary>
        public bool CanWrite { get; }

        /// <summary>Gets the identity name.</summary>
        public string Identity { get; }
    }
}

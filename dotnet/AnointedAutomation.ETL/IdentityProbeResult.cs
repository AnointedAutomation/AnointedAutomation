// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>Result of a separate read and write identity probe.</summary>
    public sealed class IdentityProbeResult
    {
        /// <summary>Creates the probe result.</summary>
        /// <param name="profile">The probed connection profile.</param>
        /// <param name="readCredential">The read credential reference.</param>
        /// <param name="readIdentity">The read identity name.</param>
        /// <param name="writeCredential">The write credential reference.</param>
        /// <param name="writeIdentity">The write identity name.</param>
        /// <exception cref="ArgumentNullException">Thrown when a reference is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an identity name is empty.</exception>
        public IdentityProbeResult(ConnectionProfile profile, CredentialRef readCredential, string readIdentity, CredentialRef writeCredential, string writeIdentity)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (readCredential == null)
            {
                throw new ArgumentNullException(nameof(readCredential));
            }

            if (writeCredential == null)
            {
                throw new ArgumentNullException(nameof(writeCredential));
            }

            if (string.IsNullOrWhiteSpace(readIdentity))
            {
                throw new ArgumentException("The read identity must not be empty.", nameof(readIdentity));
            }

            if (string.IsNullOrWhiteSpace(writeIdentity))
            {
                throw new ArgumentException("The write identity must not be empty.", nameof(writeIdentity));
            }

            Profile = profile;
            ReadCredential = readCredential;
            ReadIdentity = readIdentity;
            WriteCredential = writeCredential;
            WriteIdentity = writeIdentity;
        }

        /// <summary>Gets the probed connection profile.</summary>
        public ConnectionProfile Profile { get; }

        /// <summary>Gets the read credential reference.</summary>
        public CredentialRef ReadCredential { get; }

        /// <summary>Gets the read identity name.</summary>
        public string ReadIdentity { get; }

        /// <summary>Gets the write credential reference.</summary>
        public CredentialRef WriteCredential { get; }

        /// <summary>Gets the write identity name.</summary>
        public string WriteIdentity { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>The role a credential is probed for.</summary>
    public enum CredentialRole
    {
        /// <summary>The role was not determined.</summary>
        Unknown = 0,
        /// <summary>Read operations only.</summary>
        Read = 1,
        /// <summary>Write operations only.</summary>
        Write = 2
    }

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

    /// <summary>
    /// Inspects a resolved secret at execution time to report the identity and privileges it has
    /// on an endpoint. Implementations perform the provider specific connection check.
    /// </summary>
    public interface ICredentialIdentityInspector
    {
        /// <summary>Inspects a credential for one connection profile and role.</summary>
        /// <param name="profile">The connection profile.</param>
        /// <param name="role">The role being probed.</param>
        /// <param name="secret">The resolved secret, held in memory only.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The identity and privilege information.</returns>
        Task<CredentialIdentityInfo> InspectAsync(ConnectionProfile profile, CredentialRole role, string secret, CancellationToken cancellationToken = default);
    }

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

    /// <summary>
    /// Probes the read and write credentials of a connection profile separately and fails on a
    /// privilege mismatch: the read identity must be able to read and must not write, the write
    /// identity must be able to write, and the two identities must differ. Exceptions never
    /// include a secret.
    /// </summary>
    public sealed class ConnectionIdentityProbe
    {
        private readonly ICredentialIdentityInspector _inspector;
        private readonly ICredentialProvider _readProvider;
        private readonly ICredentialProvider _writeProvider;

        /// <summary>Creates a probe with separate read and write providers.</summary>
        /// <param name="readProvider">The provider that holds the read secret.</param>
        /// <param name="writeProvider">The provider that holds the write secret.</param>
        /// <param name="inspector">The endpoint specific identity inspector.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConnectionIdentityProbe(ICredentialProvider readProvider, ICredentialProvider writeProvider, ICredentialIdentityInspector inspector)
        {
            if (readProvider == null)
            {
                throw new ArgumentNullException(nameof(readProvider));
            }

            if (writeProvider == null)
            {
                throw new ArgumentNullException(nameof(writeProvider));
            }

            if (inspector == null)
            {
                throw new ArgumentNullException(nameof(inspector));
            }

            _readProvider = readProvider;
            _writeProvider = writeProvider;
            _inspector = inspector;
        }

        /// <summary>Probes the read identity, then the write identity, and checks the privileges.</summary>
        /// <param name="profile">The connection profile to probe.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The validated probe result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the profile is null.</exception>
        /// <exception cref="CredentialProbeException">Thrown when resolution, inspection or privilege checks fail.</exception>
        public async Task<IdentityProbeResult> ProbeAsync(ConnectionProfile profile, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            CredentialIdentityInfo readInfo = await InspectRoleAsync(profile, CredentialRole.Read, profile.ReadCredentials, _readProvider, cancellationToken).ConfigureAwait(false);
            if (!readInfo.CanRead)
            {
                throw new CredentialProbeException("Privilege mismatch: the read credential '" + profile.ReadCredentials.Key + "' cannot read.");
            }

            if (readInfo.CanWrite)
            {
                throw new CredentialProbeException("Privilege mismatch: the read credential '" + profile.ReadCredentials.Key + "' can write.");
            }

            CredentialIdentityInfo writeInfo = await InspectRoleAsync(profile, CredentialRole.Write, profile.WriteCredentials, _writeProvider, cancellationToken).ConfigureAwait(false);
            if (!writeInfo.CanWrite)
            {
                throw new CredentialProbeException("Privilege mismatch: the write credential '" + profile.WriteCredentials.Key + "' cannot write.");
            }

            if (string.Equals(readInfo.Identity, writeInfo.Identity, StringComparison.Ordinal))
            {
                throw new CredentialProbeException("Privilege mismatch: the read and write credentials resolve to the same identity '" + readInfo.Identity + "'.");
            }

            return new IdentityProbeResult(profile, profile.ReadCredentials, readInfo.Identity, profile.WriteCredentials, writeInfo.Identity);
        }

        private async Task<CredentialIdentityInfo> InspectRoleAsync(ConnectionProfile profile, CredentialRole role, CredentialRef credential, ICredentialProvider provider, CancellationToken cancellationToken)
        {
            string secret;
            try
            {
                secret = await provider.ResolveAsync(credential, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                string message = "Could not resolve the " + role + " credential '" + credential.ProviderId + "/" + credential.Key + "': " + ex.GetType().Name + ": " + ConnectionStringRedactor.Redact(ex.Message);
                LogMessage.Warning(message, ("provider", credential.ProviderId), ("credential", credential.Key), ("role", role), ("exceptionType", ex.GetType().Name));
                throw new CredentialProbeException(message);
            }

            try
            {
                return await _inspector.InspectAsync(profile, role, secret, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                string message = "Could not inspect the " + role + " credential '" + credential.ProviderId + "/" + credential.Key + "': " + ex.GetType().Name + ": " + ConnectionStringRedactor.Redact(ConnectionStringRedactor.RedactSecret(ex.Message, secret));
                LogMessage.Warning(message, ("provider", credential.ProviderId), ("credential", credential.Key), ("role", role), ("exceptionType", ex.GetType().Name));
                throw new CredentialProbeException(message);
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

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

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Renci.SshNet;

namespace AnointedAutomation.ETL
{
    /// <summary>Creates connected SSH.NET SFTP sessions with host-key pinning or known-hosts trust and secret resolution.</summary>
    public sealed class SftpConnectionFactory : ISftpConnectionFactory
    {
        /// <summary>Creates a connected session.</summary>
        /// <param name="endpoint">The SFTP endpoint.</param>
        /// <param name="options">The exchange options.</param>
        /// <param name="credentials">The credential provider.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The connected session.</returns>
        /// <exception cref="FileExchangeException">Thrown when credentials cannot be resolved, the host key is not trusted, or the connection fails.</exception>
        public async Task<ISftpConnection> Create(
            FileExchangeEndpoint endpoint,
            FileExchangeOptions options,
            ICredentialProvider credentials,
            CancellationToken cancellationToken)
        {
            if (endpoint == null)
            {
                throw new ArgumentNullException(nameof(endpoint));
            }

            if (endpoint.EffectiveKind != FileExchangeKind.Sftp)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP connection requires an SFTP endpoint.");
            }

            if (credentials == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP connection requires a credential provider.");
            }

            if (credentials == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP credential provider is required.");
            }

            endpoint.Validate();
            options.Validate();

            CredentialRef credentialRef = endpoint.Credentials ?? throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP endpoint requires a credential reference.");
            string secret;
            try
            {
                secret = await credentials.ResolveAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogMessage.Warning("SFTP credential resolution failed for host " + endpoint.Host + " user " + endpoint.Username + ".");                throw new FileExchangeException(
                    FileExchangeErrors.TransportError,
                    "The SFTP credential could not be resolved for " + endpoint.Host + "/" + endpoint.Username + ".",
                    ex);
            }

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new FileExchangeException(FileExchangeErrors.TransportError, "The SFTP credential is empty for " + endpoint.Host + "/" + endpoint.Username + ".");
            }

            AuthenticationMethod authentication;
            try
            {
                authentication = endpoint.CredentialKind == CredentialKind.PrivateKey
                    ? new PrivateKeyAuthenticationMethod(endpoint.Username, new PrivateKeyFile(secret))
                    : new PasswordAuthenticationMethod(endpoint.Username, secret);
            }
            catch (Exception ex)
            {
                LogMessage.Warning("SFTP credential construction failed for host " + endpoint.Host + ".");                throw new FileExchangeException(
                    FileExchangeErrors.TransportError,
                    "The SFTP credential could not be prepared for " + endpoint.Host + "/",
                    ex);
            }

            ConnectionInfo connectionInfo = new ConnectionInfo(endpoint.Host, endpoint.EffectivePort, endpoint.Username, authentication);
            connectionInfo.Timeout = options.ConnectionTimeout;
            SftpClient client = new SftpClient(connectionInfo);
            client.OperationTimeout = options.TransferTimeout;
            client.BufferSize = 32 * 1024;

            bool trusted = false;
            string? hostKeyReason = null;
            client.HostKeyReceived += (sender, e) =>
            {
                if (HostKeyVerifier.IsTrusted(endpoint, e.HostKey, out string reason))
                {
                    trusted = true;
                    hostKeyReason = null;
                }
                else
                {
                    trusted = false;
                    hostKeyReason = reason;
                    e.CanTrust = false;
                }
            };

            try
            {
                Task connectTask = Task.Run(() => client.Connect());
                Task completed = await Task.WhenAny(connectTask, Task.Delay(options.ConnectionTimeout, cancellationToken)).ConfigureAwait(false);
                if (completed != connectTask)
                {
                    client.Disconnect();
                    client.Dispose();
                    throw new TimeoutException("The SFTP connection to " + endpoint.Host + ":" + endpoint.EffectivePort + " timed out.");
                }

                await connectTask.ConfigureAwait(false);
                if (!trusted)
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.HostKeyMismatch,
                        "The SFTP host key for " + endpoint.Host + ":" + endpoint.EffectivePort + " was not trusted: " + (hostKeyReason ?? "unknown reason"));
                }

                return new SftpConnection(client);
            }
            catch (OperationCanceledException)
            {
                SafeDispose(client);
                throw;
            }
            catch (FileExchangeException)
            {
                SafeDispose(client);
                throw;
            }
            catch (Exception ex)
            {
                SafeDispose(client);
                LogMessage.Warning("SFTP connection failed for " + endpoint.Host + ":" + endpoint.EffectivePort + " user " + endpoint.Username + ".");                throw new FileExchangeException(
                    FileExchangeErrors.TransportError,
                    "The SFTP connection to " + endpoint.Host + ":" + endpoint.EffectivePort + " failed.",
                    ex);
            }
        }

        private static void SafeDispose(SftpClient client)
        {
            try
            {
                client.Disconnect();
            }
            catch (Exception)
            {
                LogMessage.Warning("SFTP disconnect failed.");
            }

            try
            {
                client.Dispose();
            }
            catch (Exception)
            {
                LogMessage.Warning("SFTP dispose failed.");
            }
        }
    }
}
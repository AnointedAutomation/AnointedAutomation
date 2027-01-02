// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// No-op credential provider that always fails to resolve. Used when no secret management is
    /// configured; every resolution fails secure.
    /// </summary>
    public sealed class NoCredentialProvider : ICredentialProvider
    {
        /// <inheritdoc />
        public string ProviderId
        {
            get { return "none"; }
        }

        /// <inheritdoc />
        public Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateCredentialRef(credentialRef);
            return Task.FromException<string>(new InvalidOperationException("No credential provider configured; cannot resolve secret."));
        }

        /// <inheritdoc />
        public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateCredentialRef(credentialRef);
            return new ValueTask<(bool success, string? secret)>((false, null));
        }

        private static void ValidateCredentialRef(CredentialRef credentialRef)
        {
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }
        }
    }
}

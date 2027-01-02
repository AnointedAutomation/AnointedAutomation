// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Operating system keychain or customer vault provider contract. Implementations must fail
    /// secure when the keychain is locked, missing or unavailable; they never fall back to plaintext.
    /// </summary>
    public interface IKeychainCredentialProvider : ICredentialProvider
    {
        /// <summary>Gets the platform name (for example "windows", "macos" or "linux").</summary>
        string Platform { get; }

        /// <summary>Checks whether the OS keychain or vault is available for reads.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when the keychain is available.</returns>
        Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
    }
}

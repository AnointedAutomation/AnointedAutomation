// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>
    /// Verifies one signature. The default implementation covers ECDSA P-256/P-384 and RSA; a host can register
    /// another implementation for Ed25519, which the .NET base class library does not provide.
    /// </summary>
    public interface IWebBotAuthSignatureVerifier
    {
        /// <summary>Verifies a signature over a signature base.</summary>
        /// <param name="algorithm">The algorithm, in JOSE (ES256) or RFC 9421 (ecdsa-p256-sha256) spelling.</param>
        /// <param name="key">The public key from the agent's directory.</param>
        /// <param name="signatureBase">The UTF-8 signature base bytes.</param>
        /// <param name="signature">The signature bytes.</param>
        /// <returns>Valid, Invalid or Unsupported.</returns>
        WebBotAuthSignatureCheck Verify(string algorithm, WebBotAuthKey key, byte[] signatureBase, byte[] signature);
    }
}

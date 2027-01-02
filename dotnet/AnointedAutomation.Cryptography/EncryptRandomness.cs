// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The fixed randomness of an encryption, used by tests and the vector generator to reproduce an envelope byte
    /// for byte.
    /// </summary>
    internal sealed record EncryptRandomness(byte[] EphemeralPrivateKey, byte[] ContentKey, byte[] ContentNonce, IReadOnlyList<byte[]> WrapNonces);
}

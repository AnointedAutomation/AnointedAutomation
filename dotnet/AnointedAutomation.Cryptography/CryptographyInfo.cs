// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Describes the fixed sizes that this package uses across its primitives.
    /// </summary>
    public static class CryptographyInfo
    {
        /// <summary>
        /// The length, in bytes, of every symmetric key in this package.
        /// </summary>
        public const int KeyLength = AesGcm256.KeyLength;
    }
}

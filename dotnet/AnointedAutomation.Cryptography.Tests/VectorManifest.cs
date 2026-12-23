// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Lists every vector file in the corpus and names the test class that consumes it. A file that no test consumes
    /// stays in <see cref="Pending"/> until the issue that implements its primitive moves it to <see cref="Covered"/>.
    /// </summary>
    internal static class VectorManifest
    {
        /// <summary>
        /// Gets the vector files that a test class consumes, keyed by the file path relative to <c>Vectors/</c>
        /// (for example <c>Wycheproof/x25519_test.json</c>) and mapping to the full name of the consuming test class.
        /// </summary>
        internal static IReadOnlyDictionary<string, string> Covered { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Own/backup-container.json"] = "AnointedAutomation.Cryptography.Tests.BackupContainerTests",
            ["Own/blob.json"] = "AnointedAutomation.Cryptography.Tests.BlobCryptoTests",
            ["Own/channel-message.json"] = "AnointedAutomation.Cryptography.Tests.ChannelCryptoTests",
            ["Own/contact-code.json"] = "AnointedAutomation.Cryptography.Tests.IdentityVerificationTests",
            ["Own/device-link.json"] = "AnointedAutomation.Cryptography.Tests.DeviceLinkTests",
            ["Own/envelope.json"] = "AnointedAutomation.Cryptography.Tests.MessageEnvelopeTests",
            ["Own/franking.json"] = "AnointedAutomation.Cryptography.Tests.MessageFrankingTests",
            ["Own/identity.json"] = "AnointedAutomation.Cryptography.Tests.IdentityTests",
            ["Own/recovery-backup.json"] = "AnointedAutomation.Cryptography.Tests.RecoveryBackupTests",
            ["Own/safety-number.json"] = "AnointedAutomation.Cryptography.Tests.IdentityVerificationTests",
            ["Own/voice-key.json"] = "AnointedAutomation.Cryptography.Tests.VoiceKeysTests",
            ["Wycheproof/aes_gcm_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
            ["Wycheproof/chacha20_poly1305_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofPrimitiveTests",
            ["Wycheproof/ed25519_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
            ["Wycheproof/hkdf_sha256_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
            ["Wycheproof/pbkdf2_hmacsha256_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
            ["Wycheproof/pbkdf2_hmacsha512_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
            ["Wycheproof/x25519_test.json"] = "AnointedAutomation.Cryptography.Tests.WycheproofTests",
        };

        /// <summary>
        /// Gets the vector files that are committed but not yet consumed by a test class, as paths relative to
        /// <c>Vectors/</c>.
        /// </summary>
        internal static IReadOnlyCollection<string> Pending { get; } = Array.Empty<string>();
    }
}

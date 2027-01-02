// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Reflection;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>
    /// Proves the chat relay cannot decrypt: every method of every chat relay type is inspected, and it may call only the
    /// identity check and the franking API from Cryptography, never a cipher, key agreement or envelope type.
    /// </summary>
    public sealed class ChatRelayDoesNotReferenceDecryptionTests
    {
        private static readonly string[] ForbiddenNames = new[]
        {
            "AesGcm256",
            "X25519",
            "MessageEnvelope",
            "ChannelCrypto",
            "BackupContainer"
        };

        /// <summary>Proves no chat relay type's IL names a decryption type.</summary>
        [Fact]
        public void ChatRelayTypes_ReferenceNoDecryptionType()
        {
            // Arrange
            List<string> found = new List<string>();
            Assembly assembly = typeof(ChatRelayServer).Assembly;

            // Act
            foreach (Type type in assembly.GetTypes())
            {
                bool matches = string.Equals(type.Namespace, "AnointedAutomation.Voice.Chat", StringComparison.Ordinal) && IlTypeReferenceScan.IsScannable(type);
                if (matches)
                {
                    found.AddRange(IlTypeReferenceScan.Find(type, ForbiddenNames));
                }
            }

            // Assert
            Assert.Empty(found);
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Reflection;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>
    /// Proves the relay cannot decrypt media: the IL of every voice server-side type is inspected, and none of them may
    /// reference the client cipher, the assembler or the AES-GCM primitive.
    /// </summary>
    public sealed class VoiceRelayDoesNotReferenceMediaCryptoTests
    {
        private static readonly string[] ForbiddenNames = new[]
        {
            "MediaCipher",
            "MediaFrameAssembler",
            "AesGcm256"
        };

        /// <summary>Proves no voice server-side type's IL references the media crypto types.</summary>
        [Fact]
        public void VoiceServerTypes_ReferenceNoMediaCrypto()
        {
            // Arrange
            List<string> found = new List<string>();
            Assembly assembly = typeof(VoiceServer).Assembly;

            // Act
            foreach (Type type in assembly.GetTypes())
            {
                bool matches = string.Equals(type.Namespace, "AnointedAutomation.Voice", StringComparison.Ordinal) && IlTypeReferenceScan.IsScannable(type);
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

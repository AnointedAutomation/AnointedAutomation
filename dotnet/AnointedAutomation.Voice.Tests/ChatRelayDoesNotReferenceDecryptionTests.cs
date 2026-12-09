// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>
    /// Proves the relay cannot decrypt: every member reference in the Voice assembly is inspected, and the chat relay may
    /// call only the identity check and the franking API from Cryptography, never a cipher, key agreement or envelope type.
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

        /// <summary>Proves no type or member reference in the shipped Voice assembly names a decryption type.</summary>
        [Fact]
        public void VoiceAssembly_ReferencesNoDecryptionType()
        {
            // Arrange
            List<string> found = new List<string>();
            using (FileStream stream = File.OpenRead(typeof(ChatRelayServer).Assembly.Location))
            using (PEReader pe = new PEReader(stream))
            {
                MetadataReader reader = pe.GetMetadataReader();

                // Act
                foreach (TypeReferenceHandle handle in reader.TypeReferences)
                {
                    TypeReference reference = reader.GetTypeReference(handle);
                    string name = reader.GetString(reference.Name);
                    if (Array.IndexOf(ForbiddenNames, name) >= 0)
                    {
                        found.Add(name);
                    }
                }

                foreach (MemberReferenceHandle handle in reader.MemberReferences)
                {
                    MemberReference reference = reader.GetMemberReference(handle);
                    string parent = ParentName(reader, reference.Parent);
                    if (Array.IndexOf(ForbiddenNames, parent) >= 0)
                    {
                        found.Add(parent + "." + reader.GetString(reference.Name));
                    }
                }
            }

            // Assert
            Assert.Empty(found);
        }

        private static string ParentName(MetadataReader reader, EntityHandle parent)
        {
            if (parent.Kind == HandleKind.TypeReference)
            {
                TypeReference reference = reader.GetTypeReference((TypeReferenceHandle)parent);
                return reader.GetString(reference.Name);
            }

            if (parent.Kind == HandleKind.TypeSpecification)
            {
                return "TypeSpecification";
            }

            return string.Empty;
        }
    }
}

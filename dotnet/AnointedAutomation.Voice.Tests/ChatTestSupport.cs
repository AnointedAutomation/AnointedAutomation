// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice.Chat;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Certificates, keys and payload builders shared by the chat relay tests.</summary>
    internal static class ChatTestSupport
    {

        /// <summary>Builds a valid published bundle payload with a signed prekey and the requested one-time prekeys.</summary>
        internal static byte[] BundlePayload(byte seedByte, int prekeys)
        {
            byte[] seed = Fill(seedByte, Ed25519.SeedLength);
            byte[] identity = new byte[Ed25519.PublicKeyLength];
            Ed25519.PublicKeyFromSeed(seed, identity);
            byte[] signedPrekey = Fill((byte)(seedByte + 1), 32);
            byte[] signature = new byte[Ed25519.SignatureLength];
            Ed25519.Sign(seed, signedPrekey, signature);
            List<uint> ids = new List<uint>(prekeys);
            List<byte[]> keys = new List<byte[]>(prekeys);
            for (int index = 0; index < prekeys; index++)
            {
                ids.Add((uint)(index + 1));
                keys.Add(Fill((byte)(index + 40), 32));
            }

            return ChatCodec.WriteBundle(new ChatBundle(identity, 11, 12, signedPrekey, signature, ids, keys));
        }

        internal static X509Certificate2 CreateCertificate()
        {
            return VoiceFixtures.CreateCertificate();
        }

        internal static X509Certificate2 CreateEcdsaCertificate()
        {
            using (ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
            {
                CertificateRequest request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
                SubjectAlternativeNameBuilder san = new SubjectAlternativeNameBuilder();
                san.AddDnsName("localhost");
                request.CertificateExtensions.Add(san.Build());
                using (X509Certificate2 created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)))
                {
                    return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
                }
            }
        }

        internal static byte[] Fill(byte value, int length)
        {
            return AnointedAutomation.Testing.ByteFixtures.Fill(value, length);
        }

        /// <summary>Seals a message and returns its commitment, with the franking key in <paramref name="frankingKey"/>.</summary>
        internal static byte[] Frank(byte[] message, out byte[] frankingKey)
        {
            FrankedContent franked = MessageFranking.Seal(message);
            bool opened = MessageFranking.TryOpen(franked.CopyContent(), out frankingKey, out _);
            if (!opened)
            {
                throw new InvalidOperationException("Sealed content must hold a franking key.");
            }

            return franked.CopyCommitment();
        }

        /// <summary>Parses a bundle result into its status and devices.</summary>
        internal static (ChatStatus Status, IReadOnlyList<ChatDeviceBundle> Devices) ParseBundleResult(byte[] payload)
        {
            if (!ChatCodec.TryReadBundleResult(payload, out ChatStatus status, out IReadOnlyList<ChatDeviceBundle> devices))
            {
                throw new InvalidOperationException("Bundle result is malformed.");
            }

            return (status, devices);
        }

        /// <summary>Parses a deliver payload into the queued message it carries.</summary>
        internal static ChatQueuedMessage ParseDeliver(byte[] payload)
        {
            if (!ChatCodec.TryReadDeliver(payload, out ChatQueuedMessage? message) || message == null)
            {
                throw new InvalidOperationException("Deliver payload is malformed.");
            }

            return message;
        }

        internal static RemoteCertificateValidationCallback Pin(X509Certificate2 certificate)
        {
            string thumbprint = certificate.GetCertHashString(HashAlgorithmName.SHA256);
            return (sender, presented, chain, errors) => presented != null
                && string.Equals(presented.GetCertHashString(HashAlgorithmName.SHA256), thumbprint, StringComparison.OrdinalIgnoreCase);
        }

        internal static ChatReport ReportFrom(ChatQueuedMessage delivered, string reporter, byte[] frankingKey, byte[] message)
        {
            return new ChatReport(reporter, new ChatMessageOrigin(delivered.SenderUserId, delivered.SenderDeviceId, delivered.MessageId.ToArray(), delivered.ServerTimeMs), delivered.Commitment.ToArray(), delivered.Stamp.ToArray(), frankingKey, message);
        }

        internal static byte[] ReportPayload(ChatReport report)
        {
            return ChatCodec.WriteReport(new ChatMessageOrigin(report.SenderUserId, report.SenderDeviceId, report.MessageId.ToArray(), report.ServerTimeMs), report.Commitment.Span, report.Stamp.Span, report.FrankingKey.Span, report.Message.Span);
        }

        internal static byte[] SendPayload(byte[] messageId, byte[] commitment, string[] recipients, byte[] envelope)
        {
            return ChatCodec.WriteSend(messageId, commitment, recipients, envelope);
        }
    }
}

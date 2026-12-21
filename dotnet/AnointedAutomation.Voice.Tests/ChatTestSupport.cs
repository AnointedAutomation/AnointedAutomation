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

            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, identity);
            ChatCodec.WriteUInt32(payload, 11);
            ChatCodec.WriteUInt32(payload, 12);
            ChatCodec.WriteBytes(payload, signedPrekey);
            ChatCodec.WriteBytes(payload, signature);
            ChatCodec.WriteUInt16(payload, (ushort)prekeys);
            for (int index = 0; index < prekeys; index++)
            {
                ChatCodec.WriteUInt32(payload, (uint)(index + 1));
                ChatCodec.WriteBytes(payload, Fill((byte)(index + 40), 32));
            }

            return payload.ToArray();
        }
        internal static X509Certificate2 CreateCertificate()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                SubjectAlternativeNameBuilder san = new SubjectAlternativeNameBuilder();
                san.AddDnsName("localhost");
                request.CertificateExtensions.Add(san.Build());
                using (X509Certificate2 created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)))
                {
                    return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
                }
            }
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
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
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
            ChatStatus status = (ChatStatus)payload[0];
            int count = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(1, 2));
            int offset = 3;
            List<ChatDeviceBundle> devices = new List<ChatDeviceBundle>(count);
            for (int index = 0; index < count; index++)
            {
                if (!ChatCodec.TryReadString(payload, ref offset, out string? deviceId) || deviceId == null)
                {
                    throw new InvalidOperationException("Bundle result has no device id.");
                }

                byte[] identity = payload.AsSpan(offset, 32).ToArray();
                offset += 32;
                uint registrationId = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(payload.AsSpan(offset, 4));
                offset += 4;
                uint signedPrekeyId = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(payload.AsSpan(offset, 4));
                offset += 4;
                byte[] signedPrekey = payload.AsSpan(offset, 32).ToArray();
                offset += 32;
                byte[] signature = payload.AsSpan(offset, 64).ToArray();
                offset += 64;
                bool hasOtp = payload[offset] != 0;
                offset++;
                uint? otpId = null;
                byte[]? otpPublic = null;
                if (hasOtp)
                {
                    otpId = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(payload.AsSpan(offset, 4));
                    offset += 4;
                    otpPublic = payload.AsSpan(offset, 32).ToArray();
                    offset += 32;
                }

                devices.Add(new ChatDeviceBundle(deviceId, identity, registrationId, new ChatSignedPrekey(signedPrekeyId, signedPrekey, signature), otpId, otpPublic));
            }

            return (status, devices);
        }

        /// <summary>Parses a deliver payload into the queued message it carries.</summary>
        internal static ChatQueuedMessage ParseDeliver(byte[] payload)
        {
            int offset = 0;
            byte[] messageId = payload.AsSpan(offset, 16).ToArray();
            offset += 16;
            if (!ChatCodec.TryReadString(payload, ref offset, out string? senderUserId) || senderUserId == null)
            {
                throw new InvalidOperationException("Deliver payload has no sender user id.");
            }

            if (!ChatCodec.TryReadString(payload, ref offset, out string? senderDeviceId) || senderDeviceId == null)
            {
                throw new InvalidOperationException("Deliver payload has no sender device id.");
            }

            long serverTimeMs = System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(offset, 8));
            offset += 8;
            byte[] commitment = payload.AsSpan(offset, 32).ToArray();
            offset += 32;
            byte[] stamp = payload.AsSpan(offset, 32).ToArray();
            offset += 32;
            byte[] envelope = payload.AsSpan(offset).ToArray();
            return new ChatQueuedMessage(messageId, senderUserId, senderDeviceId, serverTimeMs, commitment, stamp, envelope);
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
            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, report.MessageId.Span);
            ChatCodec.WriteString(payload, report.SenderUserId);
            ChatCodec.WriteString(payload, report.SenderDeviceId);
            ChatCodec.WriteInt64(payload, report.ServerTimeMs);
            ChatCodec.WriteBytes(payload, report.Commitment.Span);
            ChatCodec.WriteBytes(payload, report.Stamp.Span);
            ChatCodec.WriteBytes(payload, report.FrankingKey.Span);
            ChatCodec.WriteBytes(payload, report.Message.Span);
            return payload.ToArray();
        }

        internal static byte[] SendPayload(byte[] messageId, byte[] commitment, string[] recipients, byte[] envelope)
        {
            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, messageId);
            ChatCodec.WriteBytes(payload, commitment);
            payload.Add((byte)recipients.Length);
            foreach (string recipient in recipients)
            {
                ChatCodec.WriteString(payload, recipient);
            }

            ChatCodec.WriteBytes(payload, envelope);
            return payload.ToArray();
        }
    }
}

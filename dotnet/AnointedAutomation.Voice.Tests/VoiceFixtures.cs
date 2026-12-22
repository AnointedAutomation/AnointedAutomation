// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Media;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    internal static class VoiceFixtures
    {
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

        internal static byte[] EpochKey(byte[] channelKey, uint epoch)
        {
            byte[] key = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(channelKey, "channel-1", epoch, key);
            return key;
        }

        internal static async Task<VoiceReceivedFrame> NextAudio(VoiceClient client, byte[] buffer, TimeSpan within)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(within))
            {
                while (true)
                {
                    VoiceReceivedFrame frame = await client.ReceiveAsync(buffer, cts.Token);
                    if (!frame.Ok || frame.Type == VoiceFrameType.AudioOut || frame.Type == VoiceFrameType.Closing)
                    {
                        return frame;
                    }
                }
            }
        }

        internal static byte[] Payload(byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, ReadOnlySpan<byte> sealedFragment)
        {
            byte[] payload = new byte[VoiceProtocol.MediaHeaderSize + sealedFragment.Length];
            payload[0] = track;
            payload[1] = flags;
            BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(2, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(6, 2), fragmentIndex);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(8, 2), fragmentCount);
            sealedFragment.CopyTo(payload.AsSpan(VoiceProtocol.MediaHeaderSize));
            return payload;
        }
    }
}

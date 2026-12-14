// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves device link requests, URIs, sealed grants and the approval code behave and refuse every bad input.</summary>
    public class DeviceLinkTests
    {
        private const long Now = 1700000000;
        private static readonly byte[] LinkNonce = Fill(0x50, 16);

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static string UriOf(byte[] payload)
        {
            return DeviceLink.UriPrefix + Base64Url.EncodeToString(payload);
        }

        /// <summary>Proves ToUri then TryParseUri round trips every field.</summary>
        [Fact]
        public void ToUriThenTryParseUri_RoundTrips()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequestWithKey("device-1", Now, Fill(0x40, 32), LinkNonce);

            // Act
            string uri = DeviceLink.ToUri(request);
            bool parsed = DeviceLink.TryParseUri(uri, out LinkRequestPublic? result);

            // Assert
            Assert.True(parsed);
            Assert.NotNull(result);
            Assert.Equal(request.DeviceId, result!.DeviceId);
            Assert.Equal(request.PublicKey, result.PublicKey);
            Assert.Equal(request.LinkNonce, result.LinkNonce);
            Assert.Equal(request.ExpiresAtUnixSeconds, result.ExpiresAtUnixSeconds);
        }

        /// <summary>Proves each of eight malformed URIs is refused without throwing.</summary>
        [Fact]
        public void TryParseUri_Malformed_ReturnsFalse()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequestWithKey("device-1", Now, Fill(0x40, 32), LinkNonce);
            string valid = DeviceLink.ToUri(request);
            byte[] payload = Base64Url.DecodeFromChars(valid.AsSpan(DeviceLink.UriPrefix.Length));
            byte[] zeroDevice = payload.AsSpan().ToArray();
            zeroDevice[1] = 0;
            byte[] longDevice = payload.AsSpan().ToArray();
            longDevice[1] = 129;
            byte[] wrongFormat = payload.AsSpan().ToArray();
            wrongFormat[0] = 0x02;
            string[] malformed = new string[]
            {
                "https://link/" + valid.Substring(DeviceLink.UriPrefix.Length),
                valid + "==",
                DeviceLink.UriPrefix + new string('A', 512),
                valid.Substring(0, valid.Length - 4),
                valid + "A",
                UriOf(zeroDevice),
                UriOf(longDevice),
                UriOf(wrongFormat)
            };

            // Act
            int accepted = 0;
            for (int index = 0; index < malformed.Length; index++)
            {
                if (DeviceLink.TryParseUri(malformed[index], out _))
                {
                    accepted++;
                }
            }

            // Assert
            Assert.Equal(0, accepted);
        }

        /// <summary>Proves SealGrant then TryOpenGrant returns the grant and the same six digit approval code.</summary>
        [Fact]
        public void SealGrantThenTryOpenGrant_ReturnsGrantAndSameCode()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequest("new-device", Now);
            byte[] expectedGrant = Encoding.UTF8.GetBytes("account grant payload");

            // Act
            byte[] sealedGrant = DeviceLink.SealGrant(request.ToPublic(), expectedGrant, Now, out string sealerCode);
            bool opened = DeviceLink.TryOpenGrant(request, sealedGrant, Now, out byte[] grant, out string openerCode);

            // Assert
            Assert.True(opened);
            Assert.Equal(expectedGrant, grant);
            Assert.Equal(6, sealerCode.Length);
            Assert.Equal(6, openerCode.Length);
            Assert.Equal(sealerCode, openerCode);
            Assert.True(int.TryParse(sealerCode, out int numeric));
            Assert.InRange(numeric, 0, 999999);
        }

        /// <summary>Proves opening a grant after the expiry returns false and sealing after it throws.</summary>
        [Fact]
        public void Grant_AfterExpiry_IsRefused()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequest("new-device", Now);
            byte[] sealedGrant = DeviceLink.SealGrant(request.ToPublic(), Encoding.UTF8.GetBytes("grant"), Now, out _);
            long afterExpiry = request.ExpiresAtUnixSeconds + 1;

            // Act
            bool opened = DeviceLink.TryOpenGrant(request, sealedGrant, afterExpiry, out byte[] grant, out _);
            Action sealAfterExpiry = () => DeviceLink.SealGrant(request.ToPublic(), Encoding.UTF8.GetBytes("grant"), afterExpiry, out _);

            // Assert
            Assert.False(opened);
            Assert.Empty(grant);
            Assert.Throws<ArgumentException>(sealAfterExpiry);
        }

        /// <summary>Proves one flipped bit in the sealed grant returns false.</summary>
        [Fact]
        public void TryOpenGrant_FlippedBit_ReturnsFalse()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequest("new-device", Now);
            byte[] sealedGrant = DeviceLink.SealGrant(request.ToPublic(), Encoding.UTF8.GetBytes("grant"), Now, out _);
            sealedGrant[20] ^= 0x01;

            // Act
            bool opened = DeviceLink.TryOpenGrant(request, sealedGrant, Now, out byte[] grant, out _);

            // Assert
            Assert.False(opened);
            Assert.Empty(grant);
        }

        /// <summary>Proves a grant sealed for one request cannot be opened with another request.</summary>
        [Fact]
        public void TryOpenGrant_OtherRequest_ReturnsFalse()
        {
            // Arrange
            using LinkRequest first = DeviceLink.CreateRequest("device-1", Now);
            using LinkRequest second = DeviceLink.CreateRequest("device-2", Now);
            byte[] sealedGrant = DeviceLink.SealGrant(first.ToPublic(), Encoding.UTF8.GetBytes("grant"), Now, out _);

            // Act
            bool opened = DeviceLink.TryOpenGrant(second, sealedGrant, Now, out byte[] grant, out _);

            // Assert
            Assert.False(opened);
            Assert.Empty(grant);
        }

        /// <summary>Proves a grant larger than 16384 bytes is refused and a non-32-byte key is refused when sealing.</summary>
        [Fact]
        public void SealGrant_TooLargeOrBadKey_Throws()
        {
            // Arrange
            using LinkRequest request = DeviceLink.CreateRequest("new-device", Now);
            byte[] tooLarge = new byte[DeviceLink.MaximumGrantLength + 1];

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => DeviceLink.SealGrant(request.ToPublic(), tooLarge, Now, out _));
            Assert.Throws<ArgumentException>(() => DeviceLink.CreateRequestWithKey("new-device", Now, new byte[31], LinkNonce));
            Assert.Throws<ArgumentException>(() => DeviceLink.CreateRequest("", Now));
        }

        /// <summary>
        /// Proves the committed vector in <c>Own/device-link.json</c> reproduces the URI, the sealed grant and the
        /// approval code byte for byte, and that the new device opens it.
        /// </summary>
        [Fact]
        public void DeviceLink_OwnVector_MatchesExpectedBytes()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "device-link.json");
            JsonElement root = document.RootElement;
            string deviceId = root.GetProperty("deviceId").GetString()!;
            long now = root.GetProperty("nowUnixSeconds").GetInt64();
            long expiresAt = root.GetProperty("expiresAtUnixSeconds").GetInt64();
            byte[] requestPrivate = TestVectors.FromHex(root.GetProperty("requestPrivateKey").GetString()!);
            byte[] linkNonce = TestVectors.FromHex(root.GetProperty("linkNonce").GetString()!);
            string expectedUri = root.GetProperty("uri").GetString()!;
            byte[] ephemeralPrivate = TestVectors.FromHex(root.GetProperty("ephemeralPrivateKey").GetString()!);
            byte[] grant = TestVectors.FromHex(root.GetProperty("grant").GetString()!);
            byte[] grantNonce = TestVectors.FromHex(root.GetProperty("grantNonce").GetString()!);
            byte[] expectedSealedGrant = TestVectors.FromHex(root.GetProperty("sealedGrant").GetString()!);
            string expectedCode = root.GetProperty("approvalCode").GetString()!;
            byte[] ephemeralPublic = new byte[32];
            X25519.PublicKeyFromPrivate(ephemeralPrivate, ephemeralPublic);
            using LinkRequest request = DeviceLink.CreateRequestWithKey(deviceId, now, requestPrivate, linkNonce);

            // Act
            string uri = DeviceLink.ToUri(request);
            byte[] sealedGrant = DeviceLink.SealGrantWithKey(request.ToPublic(), grant, now, ephemeralPrivate, ephemeralPublic, grantNonce, out string sealerCode);
            bool opened = DeviceLink.TryOpenGrant(request, expectedSealedGrant, now, out byte[] openedGrant, out string openerCode);

            // Assert
            Assert.Equal(expiresAt, request.ExpiresAtUnixSeconds);
            Assert.Equal(expectedUri, uri);
            Assert.Equal(expectedSealedGrant, sealedGrant);
            Assert.Equal(expectedCode, sealerCode);
            Assert.True(opened);
            Assert.Equal(grant, openedGrant);
            Assert.Equal(expectedCode, openerCode);
        }
    }
}

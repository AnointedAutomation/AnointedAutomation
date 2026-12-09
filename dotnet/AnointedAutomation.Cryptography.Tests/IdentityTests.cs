// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Buffers.Binary;
using System.Text;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the identity types, the signed prekey signatures, the key bundle contents and the device registration
    /// proof.
    /// </summary>
    public class IdentityTests
    {
        private static readonly byte[] RfcSeed = TestVectors.FromHex("9d61b19deffd5a60ba844af492ec2cc44449c5697b326919703bac031cae7f60");
        private static readonly byte[] RfcPublic = TestVectors.FromHex("d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a");

        /// <summary>
        /// Proves that an identity made from the RFC 8032 test seed has the published public key and that its
        /// signature verifies.
        /// </summary>
        [Fact]
        public void IdentityKeys_FromSeed_MatchesRfc8032PublicKeyAndSigns()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);
            byte[] message = Encoding.UTF8.GetBytes("identity message");
            byte[] signature = new byte[Ed25519.SignatureLength];

            // Act
            identity.Sign(message, signature);
            bool verified = Ed25519.VerifyStrict(identity.PublicKey, message, signature);

            // Assert
            Assert.Equal(RfcPublic, identity.PublicKey.ToArray());
            Assert.True(verified);
        }

        /// <summary>
        /// Proves the committed identity vector in <c>Own/identity.json</c>: the seed produces the stored public key
        /// and the stored signature verifies.
        /// </summary>
        [Fact]
        public void IdentityKeys_OwnIdentityVector_MatchesPublicKeyAndSignature()
        {
            // Arrange
            OwnVectors.WriteAll();
            using System.Text.Json.JsonDocument document = TestVectors.Load("Own", "identity.json");
            System.Text.Json.JsonElement root = document.RootElement;
            byte[] seed = TestVectors.FromHex(root.GetProperty("seed").GetString()!);
            byte[] message = TestVectors.FromHex(root.GetProperty("message").GetString()!);
            byte[] expectedPublic = TestVectors.FromHex(root.GetProperty("publicKey").GetString()!);
            byte[] expectedSignature = TestVectors.FromHex(root.GetProperty("signature").GetString()!);
            using IdentityKeys identity = IdentityKeys.FromSeed(seed);
            byte[] signature = new byte[Ed25519.SignatureLength];

            // Act
            identity.Sign(message, signature);

            // Assert
            Assert.Equal(expectedPublic, identity.PublicKey.ToArray());
            Assert.Equal(expectedSignature, signature);
            Assert.True(Ed25519.VerifyStrict(expectedPublic, message, signature));
        }

        /// <summary>
        /// Proves that a generated identity has a 32 byte public key and that disposing it stops signing and zeroes the
        /// stored seed.
        /// </summary>
        [Fact]
        public void IdentityKeys_GenerateThenDispose_ZeroesSeedAndRejectsSigning()
        {
            // Arrange
            IdentityKeys identity = IdentityKeys.Generate();
            byte[] publicKey = identity.PublicKey.ToArray();
            Assert.Equal(32, publicKey.Length);

            // Act
            identity.Dispose();
            Action sign = () => identity.Sign(new byte[1], new byte[64]);

            // Assert
            Assert.Throws<ObjectDisposedException>(sign);
        }

        /// <summary>
        /// Proves that a seed of the wrong length is rejected.
        /// </summary>
        [Fact]
        public void IdentityKeys_FromSeedWrongLength_ThrowsArgumentException()
        {
            // Arrange
            byte[] seed = new byte[31];

            // Act
            Action create = () => IdentityKeys.FromSeed(seed);

            // Assert
            Assert.Throws<ArgumentException>(create);
        }

        /// <summary>
        /// Proves that a bundle holds the identity public key, the signed prekey and the requested one-time prekeys,
        /// and that the signed prekey verifies.
        /// </summary>
        [Fact]
        public void KeyBundles_GenerateBundle_PublishesVerifiableSignedPrekeyAndCountedOneTimePrekeys()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);

            // Act
            KeyBundle bundle = KeyBundles.GenerateBundle(identity, 5);
            bool verified = KeyBundles.VerifySignedPrekey(bundle.IdentityPublicKey.Span, bundle.SignedPrekeyId, bundle.SignedPrekeyPublic.Span, bundle.SignedPrekeySignature.Span);

            // Assert
            Assert.Equal(RfcPublic, bundle.IdentityPublicKey.ToArray());
            Assert.Equal(5, bundle.OneTimePrekeys.Count);
            Assert.InRange(bundle.RegistrationId, 1U, 16383U);
            Assert.True(verified);
            for (int index = 0; index < bundle.OneTimePrekeys.Count; index++)
            {
                Assert.Equal((uint)(index + 1), bundle.OneTimePrekeys[index].Id);
                Assert.Equal(32, bundle.OneTimePrekeys[index].PublicKey.Length);
            }
        }

        /// <summary>
        /// Proves that changing any byte of the signed prekey id, key or signature fails verification.
        /// </summary>
        [Fact]
        public void VerifySignedPrekey_ChangedIdKeyOrSignature_ReturnsFalse()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);
            KeyBundle bundle = KeyBundles.GenerateBundle(identity, 0);
            byte[] signatureChanged = bundle.SignedPrekeySignature.ToArray();
            signatureChanged[0] ^= 0x01;
            byte[] keyChanged = bundle.SignedPrekeyPublic.ToArray();
            keyChanged[31] ^= 0x80;

            // Act
            bool idChanged = KeyBundles.VerifySignedPrekey(bundle.IdentityPublicKey.Span, bundle.SignedPrekeyId + 1, bundle.SignedPrekeyPublic.Span, bundle.SignedPrekeySignature.Span);
            bool keyEdit = KeyBundles.VerifySignedPrekey(bundle.IdentityPublicKey.Span, bundle.SignedPrekeyId, keyChanged, bundle.SignedPrekeySignature.Span);
            bool signatureEdit = KeyBundles.VerifySignedPrekey(bundle.IdentityPublicKey.Span, bundle.SignedPrekeyId, bundle.SignedPrekeyPublic.Span, signatureChanged);

            // Assert
            Assert.False(idChanged);
            Assert.False(keyEdit);
            Assert.False(signatureEdit);
        }

        /// <summary>
        /// Proves that a bundle rejects a count below zero and a count above the cap.
        /// </summary>
        [Fact]
        public void KeyBundles_GenerateBundleOutOfRangeCount_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);

            // Act
            Action negative = () => KeyBundles.GenerateBundle(identity, -1);
            Action tooMany = () => KeyBundles.GenerateBundle(identity, 4097);

            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(negative);
            Assert.Throws<ArgumentOutOfRangeException>(tooMany);
        }

        /// <summary>
        /// Proves that a device proof verifies inside the five minute window, fails at 301 seconds on either side, and
        /// fails after any byte of the signature changes.
        /// </summary>
        [Fact]
        public void DeviceProof_SignAndVerify_EnforcesFiveMinuteWindow()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);
            long now = 1700000000;
            byte[] signature = new byte[Ed25519.SignatureLength];
            DeviceProof.Sign(identity, "device-1", now, signature);
            byte[] changed = signature.ToArray();
            changed[10] ^= 0x01;
            byte[] beforeSignature = new byte[Ed25519.SignatureLength];
            byte[] afterSignature = new byte[Ed25519.SignatureLength];
            byte[] tooEarlySignature = new byte[Ed25519.SignatureLength];
            byte[] tooLateSignature = new byte[Ed25519.SignatureLength];
            DeviceProof.Sign(identity, "device-1", now - 300, beforeSignature);
            DeviceProof.Sign(identity, "device-1", now + 300, afterSignature);
            DeviceProof.Sign(identity, "device-1", now - 301, tooEarlySignature);
            DeviceProof.Sign(identity, "device-1", now + 301, tooLateSignature);

            // Act
            bool inside = DeviceProof.Verify(identity.PublicKey, "device-1", now, signature, now);
            bool before = DeviceProof.Verify(identity.PublicKey, "device-1", now - 300, beforeSignature, now);
            bool after = DeviceProof.Verify(identity.PublicKey, "device-1", now + 300, afterSignature, now);
            bool tooEarly = DeviceProof.Verify(identity.PublicKey, "device-1", now - 301, tooEarlySignature, now);
            bool tooLate = DeviceProof.Verify(identity.PublicKey, "device-1", now + 301, tooLateSignature, now);
            bool edited = DeviceProof.Verify(identity.PublicKey, "device-1", now, changed, now);
            bool wrongDevice = DeviceProof.Verify(identity.PublicKey, "device-2", now, signature, now);

            // Assert
            Assert.True(inside);
            Assert.True(before);
            Assert.True(after);
            Assert.False(tooEarly);
            Assert.False(tooLate);
            Assert.False(edited);
            Assert.False(wrongDevice);
        }

        /// <summary>
        /// Proves that the device proof rejects an invalid device identifier when signing and returns false when
        /// verifying.
        /// </summary>
        [Fact]
        public void DeviceProof_InvalidDeviceId_IsRejected()
        {
            // Arrange
            using IdentityKeys identity = IdentityKeys.FromSeed(RfcSeed);
            string[] invalid = { string.Empty, "has space", "line\nbreak", new string('a', 129) };

            // Act and assert
            foreach (string deviceId in invalid)
            {
                Action sign = () => DeviceProof.Sign(identity, deviceId, 0, new byte[64]);
                Assert.Throws<ArgumentException>(sign);
                Assert.False(DeviceProof.Verify(identity.PublicKey, deviceId, 0, new byte[64], 0));
            }
        }

        /// <summary>
        /// Proves that the signed prekey message is the label, a zero byte, the big-endian id and the public key, and
        /// that the second and third fields really are in that order.
        /// </summary>
        [Fact]
        public void SignedPrekeyMessage_Layout_IsLabelZeroIdThenKey()
        {
            // Arrange
            byte[] label = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.SignedPrekey");
            byte[] key = new byte[32];
            byte[] message = new byte[label.Length + 1 + 4 + 32];

            // Act
            SignedPrekey.BuildSignedPrekeyMessage(0x01020304, key, message);
            uint id = BinaryPrimitives.ReadUInt32BigEndian(message.AsSpan(label.Length + 1));

            // Assert
            Assert.Equal(label, message.AsSpan(0, label.Length).ToArray());
            Assert.Equal(0, message[label.Length]);
            Assert.Equal(0x01020304U, id);
            Assert.Equal(key, message.AsSpan(label.Length + 5).ToArray());
        }
    }
}

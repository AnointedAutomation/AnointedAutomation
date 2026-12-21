// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Generates the four own vector files from fixed inputs when the generator is enabled, so the committed files can
    /// be reproduced byte for byte.
    /// </summary>
    internal static class OwnVectors
    {
        private static readonly byte[] SenderSeed = Fill(0x01, 32);
        private static readonly byte[] RecipientASeed = Fill(0x11, 32);
        private static readonly byte[] RecipientBSeed = Fill(0x12, 32);
        private static readonly byte[] RecipientASignedPrekey = Fill(0x21, 32);
        private static readonly byte[] RecipientAOneTimePrekey = Fill(0x22, 32);
        private static readonly byte[] RecipientBSignedPrekey = Fill(0x31, 32);
        private static readonly byte[] EphemeralPrivateKey = Fill(0x41, 32);
        private static readonly byte[] ContentKey = Fill(0x51, 32);
        private static readonly byte[] ContentNonce = Fill(0x61, 12);
        private static readonly byte[] WrapNonceA = Fill(0x71, 12);
        private static readonly byte[] WrapNonceB = Fill(0x72, 12);
        private static readonly byte[] ChannelKey = Sequence(0x30, 32);
        private static readonly byte[] ChannelNonce = Sequence(0xb0, 12);
        private static readonly byte[] ChannelMessageId = Sequence(0x90, 16);

        internal static void WriteAll()
        {
            if (VectorGenerator.Enabled == false)
            {
                return;
            }

            WriteIdentity();
            WriteBlob();
            WriteRecovery();
            WriteEnvelope();
            WriteFranking();
            WriteChannelMessage();
            WriteVoiceKey();
            WriteBackupContainer();
            WriteDeviceLink();
            WriteSafetyNumber();
            WriteContactCode();
        }

        internal static JsonObject EnvelopeDocument()
        {
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            using IdentityKeys recipientA = IdentityKeys.FromSeed(RecipientASeed);
            using IdentityKeys recipientB = IdentityKeys.FromSeed(RecipientBSeed);
            byte[] signedPrekeyAPublic = PublicKeyFromPrivate(RecipientASignedPrekey);
            byte[] signedPrekeyBPublic = PublicKeyFromPrivate(RecipientBSignedPrekey);
            byte[] oneTimeAPublic = PublicKeyFromPrivate(RecipientAOneTimePrekey);
            byte[] signatureA = SignSignedPrekey(recipientA, 1, signedPrekeyAPublic);
            byte[] signatureB = SignSignedPrekey(recipientB, 1, signedPrekeyBPublic);
            RecipientDevice deviceA = new RecipientDevice("device-a", recipientA.PublicKey.ToArray(), 1, signedPrekeyAPublic, signatureA, 7, oneTimeAPublic);
            RecipientDevice deviceB = new RecipientDevice("device-b", recipientB.PublicKey.ToArray(), 1, signedPrekeyBPublic, signatureB, null, null);
            RecipientDevice[] devices = { deviceA, deviceB };
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "sender-device");
            EncryptRandomness randomness = new EncryptRandomness(EphemeralPrivateKey, ContentKey, ContentNonce, new byte[][] { WrapNonceA, WrapNonceB });
            byte[] content = Encoding.UTF8.GetBytes("the quick brown fox");
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(content, senderIdentity, devices, "conversation-1", randomness);

            JsonObject document = new JsonObject();
            document["content"] = WireEncoding.ToHex(content);
            document["senderSeed"] = WireEncoding.ToHex(SenderSeed);
            document["senderUserId"] = "user-1";
            document["senderDeviceId"] = "sender-device";
            document["conversationId"] = "conversation-1";
            document["ephemeralScalar"] = WireEncoding.ToHex(EphemeralPrivateKey);
            document["contentKey"] = WireEncoding.ToHex(ContentKey);
            document["contentNonce"] = WireEncoding.ToHex(ContentNonce);
            JsonArray wrapNonces = new JsonArray();
            wrapNonces.Add(WireEncoding.ToHex(WrapNonceA));
            wrapNonces.Add(WireEncoding.ToHex(WrapNonceB));
            document["wrapNonces"] = wrapNonces;
            JsonArray deviceArray = new JsonArray();
            deviceArray.Add(DeviceJson("device-a", RecipientASeed, RecipientASignedPrekey, 1, RecipientAOneTimePrekey, 7));
            deviceArray.Add(DeviceJson("device-b", RecipientBSeed, RecipientBSignedPrekey, 1, null, null));
            document["devices"] = deviceArray;
            document["envelope"] = WireEncoding.ToHex(envelope.Bytes);
            return document;
        }

        internal static byte[] PublicKeyFromPrivate(byte[] privateKey)
        {
            byte[] publicKey = new byte[X25519.KeyLength];
            X25519.PublicKeyFromPrivate(privateKey, publicKey);
            return publicKey;
        }

        internal static byte[] SignSignedPrekey(IdentityKeys identity, uint id, byte[] prekeyPublic)
        {
            byte[] message = new byte[SignedPrekeyMessage.Length];
            SignedPrekey.BuildSignedPrekeyMessage(id, prekeyPublic, message);
            byte[] signature = new byte[Ed25519.SignatureLength];
            identity.Sign(message, signature);
            return signature;
        }

        private static void WriteIdentity()
        {
            byte[] seed = TestVectors.FromHex("9d61b19deffd5a60ba844af492ec2cc44449c5697b326919703bac031cae7f60");
            byte[] message = Encoding.UTF8.GetBytes("AnointedAutomation identity vector");
            using IdentityKeys identity = IdentityKeys.FromSeed(seed);
            byte[] signature = new byte[Ed25519.SignatureLength];
            identity.Sign(message, signature);
            JsonObject document = new JsonObject();
            document["seed"] = WireEncoding.ToHex(seed);
            document["message"] = WireEncoding.ToHex(message);
            document["publicKey"] = WireEncoding.ToHex(identity.PublicKey.ToArray());
            document["signature"] = WireEncoding.ToHex(signature);
            VectorGenerator.Write("identity.json", document.ToJsonString());
        }

        private static void WriteBlob()
        {
            byte[] key = Fill(0x00, 32);
            byte[] plaintext = TestVectors.FromHex("000102030405060708090a0b0c0d0e0f");
            byte[] aad = Encoding.UTF8.GetBytes("blob-aad");
            byte[] nonce = TestVectors.FromHex("000102030405060708090a0b");
            byte[] sealedBlob = BlobCrypto.SealWithNonce(key, nonce, plaintext, aad);
            JsonObject document = new JsonObject();
            document["key"] = WireEncoding.ToHex(key);
            document["plaintext"] = WireEncoding.ToHex(plaintext);
            document["aad"] = WireEncoding.ToHex(aad);
            document["nonce"] = WireEncoding.ToHex(nonce);
            document["sealed"] = WireEncoding.ToHex(sealedBlob);
            VectorGenerator.Write("blob.json", document.ToJsonString());
        }

        private static void WriteRecovery()
        {
            string passphrase = Encoding.UTF8.GetString(TestVectors.FromHex("766563746f722d6f6e6c792d746573742d696e707574"));
            byte[] plaintext = TestVectors.FromHex("0102030405060708090a0b0c0d0e0f");
            byte[] salt = TestVectors.FromHex("000102030405060708090a0b0c0d0e0f");
            byte[] nonce = TestVectors.FromHex("101112131415161718191a1b");
            byte[] sealedBackup = RecoveryBackup.SealWithSalt(passphrase, salt, nonce, plaintext);
            JsonObject document = new JsonObject();
            document["passphrase"] = passphrase;
            document["plaintext"] = WireEncoding.ToHex(plaintext);
            document["salt"] = WireEncoding.ToHex(salt);
            document["nonce"] = WireEncoding.ToHex(nonce);
            document["sealed"] = WireEncoding.ToHex(sealedBackup);
            VectorGenerator.Write("recovery-backup.json", document.ToJsonString());
        }

        private static void WriteEnvelope()
        {
            VectorGenerator.Write("envelope.json", EnvelopeDocument().ToJsonString());
        }

        private static void WriteFranking()
        {
            byte[] frankingKey = Sequence(0x00, 32);
            byte[] message = Encoding.UTF8.GetBytes("franking vector message");
            byte[] serverKey = Sequence(0x20, 32);
            byte[] messageId = Sequence(0xa0, 16);
            FrankedContent franked = MessageFranking.SealWithKey(frankingKey, message);
            byte[] stamp = MessageFranking.ServerStamp(serverKey, franked.CopyCommitment(), "vector-user", "vector-device", messageId, 1700000000000);
            JsonObject document = new JsonObject();
            document["frankingKey"] = WireEncoding.ToHex(frankingKey);
            document["message"] = WireEncoding.ToHex(message);
            document["serverKey"] = WireEncoding.ToHex(serverKey);
            document["senderUserId"] = "vector-user";
            document["senderDeviceId"] = "vector-device";
            document["messageId"] = WireEncoding.ToHex(messageId);
            document["serverTimeMs"] = 1700000000000L;
            document["content"] = WireEncoding.ToHex(franked.CopyContent());
            document["commitment"] = WireEncoding.ToHex(franked.CopyCommitment());
            document["stamp"] = WireEncoding.ToHex(stamp);
            VectorGenerator.Write("franking.json", document.ToJsonString());
        }

        private static void WriteChannelMessage()
        {
            byte[] content = Encoding.UTF8.GetBytes("channel vector message");
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(3, ChannelKey, 1000);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "device-a");
            byte[] wire = ChannelCrypto.EncryptWithRandomness(content, "channel-1", keyring, senderIdentity, ChannelNonce, ChannelMessageId);
            JsonObject document = new JsonObject();
            document["channelKey"] = WireEncoding.ToHex(ChannelKey);
            document["epoch"] = 3L;
            document["createdUnixSeconds"] = 1000L;
            document["channelId"] = "channel-1";
            document["content"] = WireEncoding.ToHex(content);
            document["nonce"] = WireEncoding.ToHex(ChannelNonce);
            document["messageId"] = WireEncoding.ToHex(ChannelMessageId);
            document["senderSeed"] = WireEncoding.ToHex(SenderSeed);
            document["senderUserId"] = "user-1";
            document["senderDeviceId"] = "device-a";
            document["wire"] = WireEncoding.ToHex(wire);
            VectorGenerator.Write("channel-message.json", document.ToJsonString());
        }

        private static void WriteVoiceKey()
        {
            byte[] key = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel-1", 3, key);
            JsonObject document = new JsonObject();
            document["channelKey"] = WireEncoding.ToHex(ChannelKey);
            document["channelId"] = "channel-1";
            document["epoch"] = 3L;
            document["key"] = WireEncoding.ToHex(key);
            VectorGenerator.Write("voice-key.json", document.ToJsonString());
        }

        private static void WriteBackupContainer()
        {
            string passphrase = "backup-vector-password";
            byte[] plaintext = Sequence(0x00, 5000);
            byte[] salt = Sequence(0x10, 16);
            byte[] noncePrefix = Sequence(0x20, 7);
            byte[] sealedBackup = BackupContainer.SealWithRandomness(passphrase, plaintext, salt, noncePrefix, 4096);
            JsonObject document = new JsonObject();
            document["passphrase"] = passphrase;
            document["plaintext"] = WireEncoding.ToHex(plaintext);
            document["salt"] = WireEncoding.ToHex(salt);
            document["noncePrefix"] = WireEncoding.ToHex(noncePrefix);
            document["segmentSize"] = 4096L;
            document["sealed"] = WireEncoding.ToHex(sealedBackup);
            VectorGenerator.Write("backup-container.json", document.ToJsonString());
        }

        private static void WriteDeviceLink()
        {
            long now = 1700000000;
            byte[] requestPrivate = Sequence(0x40, 32);
            byte[] linkNonce = Sequence(0x50, 16);
            using LinkRequest request = DeviceLink.CreateRequestWithKey("new-device", now, requestPrivate, linkNonce);
            string uri = DeviceLink.ToUri(request);
            byte[] ephemeralPrivate = Sequence(0x60, 32);
            byte[] ephemeralPublic = PublicKeyFromPrivate(ephemeralPrivate);
            byte[] grantNonce = Sequence(0x70, 12);
            byte[] grant = Encoding.UTF8.GetBytes("device link grant");
            byte[] sealedGrant = DeviceLink.SealGrantWithKey(request.ToPublic(), grant, now, ephemeralPrivate, ephemeralPublic, grantNonce, out string approvalCode);
            JsonObject document = new JsonObject();
            document["deviceId"] = "new-device";
            document["nowUnixSeconds"] = now;
            document["expiresAtUnixSeconds"] = request.ExpiresAtUnixSeconds;
            document["requestPrivateKey"] = WireEncoding.ToHex(requestPrivate);
            document["linkNonce"] = WireEncoding.ToHex(linkNonce);
            document["uri"] = uri;
            document["ephemeralPrivateKey"] = WireEncoding.ToHex(ephemeralPrivate);
            document["grant"] = WireEncoding.ToHex(grant);
            document["grantNonce"] = WireEncoding.ToHex(grantNonce);
            document["sealedGrant"] = WireEncoding.ToHex(sealedGrant);
            document["approvalCode"] = approvalCode;
            VectorGenerator.Write("device-link.json", document.ToJsonString());
        }

        private static void WriteSafetyNumber()
        {
            byte[] keyA = new byte[Ed25519.PublicKeyLength];
            Ed25519.PublicKeyFromSeed(SenderSeed, keyA);
            byte[] keyB = new byte[Ed25519.PublicKeyLength];
            Ed25519.PublicKeyFromSeed(RecipientASeed, keyB);
            string number = IdentityVerification.SafetyNumber(keyA, "user-a", keyB, "user-b");
            JsonObject document = new JsonObject();
            document["identityKeyA"] = WireEncoding.ToHex(keyA);
            document["userIdA"] = "user-a";
            document["identityKeyB"] = WireEncoding.ToHex(keyB);
            document["userIdB"] = "user-b";
            document["safetyNumber"] = number;
            VectorGenerator.Write("safety-number.json", document.ToJsonString());
        }

        private static void WriteContactCode()
        {
            byte[] first = Sequence(0x80, 32);
            byte[] second = Sequence(0xa0, 32);
            byte[][] keys = new byte[][] { second, first };
            string code = IdentityVerification.ContactCode("user-1", keys);
            JsonObject document = new JsonObject();
            document["userId"] = "user-1";
            JsonArray keyArray = new JsonArray();
            keyArray.Add(WireEncoding.ToHex(second));
            keyArray.Add(WireEncoding.ToHex(first));
            document["deviceIdentityKeys"] = keyArray;
            document["contactCode"] = code;
            VectorGenerator.Write("contact-code.json", document.ToJsonString());
        }

        private static byte[] Sequence(byte start, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = (byte)(start + index);
            }

            return bytes;
        }

        private static JsonObject DeviceJson(string deviceId, byte[] identitySeed, byte[] signedPrekeyPrivateKey, uint signedPrekeyId, byte[]? oneTimePrekeyPrivateKey, uint? oneTimePrekeyId)
        {
            JsonObject device = new JsonObject();
            device["deviceId"] = deviceId;
            device["identitySeed"] = WireEncoding.ToHex(identitySeed);
            device["signedPrekeyScalar"] = WireEncoding.ToHex(signedPrekeyPrivateKey);
            device["signedPrekeyId"] = (long)signedPrekeyId;
            if (oneTimePrekeyPrivateKey != null)
            {
                device["oneTimePrekeyScalar"] = WireEncoding.ToHex(oneTimePrekeyPrivateKey);
            }

            if (oneTimePrekeyId.HasValue)
            {
                device["oneTimePrekeyId"] = (long)oneTimePrekeyId.Value;
            }

            return device;
        }

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }
    }

}

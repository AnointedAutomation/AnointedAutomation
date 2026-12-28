// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Encodes and decodes chat relay payloads. Every read method returns false instead of throwing on malformed input;
    /// every payload is length checked before it is touched.
    /// </summary>
    internal static class ChatCodec
    {
        internal const int CommitmentLength = 32;
        internal const int KeyLength = 32;
        internal const int MessageIdLength = 16;
        internal const int SignatureLength = 64;
        internal const int StampLength = 32;

        internal static bool TryReadAck(ReadOnlySpan<byte> payload, out byte[] messageId)
        {
            messageId = Array.Empty<byte>();
            if (payload.Length != MessageIdLength)
            {
                return false;
            }

            messageId = payload.ToArray();
            return true;
        }

        internal static bool TryReadBundle(ReadOnlySpan<byte> payload, out ChatBundle? bundle)
        {
            bundle = null;
            int offset = 0;
            if (payload.Length < KeyLength + 4 + 4 + KeyLength + SignatureLength + 2)
            {
                return false;
            }

            byte[] identityKey = payload.Slice(offset, KeyLength).ToArray();
            offset += KeyLength;
            uint registrationId = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4));
            offset += 4;
            uint signedPrekeyId = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4));
            offset += 4;
            byte[] signedPrekey = payload.Slice(offset, KeyLength).ToArray();
            offset += KeyLength;
            byte[] signature = payload.Slice(offset, SignatureLength).ToArray();
            offset += SignatureLength;
            int otpCount = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(offset, 2));
            offset += 2;
            if (payload.Length - offset != otpCount * (4 + KeyLength))
            {
                return false;
            }

            List<uint> ids = new List<uint>(otpCount);
            List<byte[]> keys = new List<byte[]>(otpCount);
            for (int index = 0; index < otpCount; index++)
            {
                ids.Add(BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4)));
                offset += 4;
                keys.Add(payload.Slice(offset, KeyLength).ToArray());
                offset += KeyLength;
            }

            bundle = new ChatBundle(identityKey, registrationId, signedPrekeyId, signedPrekey, signature, ids, keys);
            return true;
        }

        /// <summary>Reads a BundleResult payload: status, device count, then each device bundle.</summary>
        /// <param name="payload">The frame payload.</param>
        /// <param name="status">The result status.</param>
        /// <param name="devices">The device bundles, empty unless the status is Ok.</param>
        /// <returns>True when the payload is well formed.</returns>
        internal static bool TryReadBundleResult(ReadOnlySpan<byte> payload, out ChatStatus status, out IReadOnlyList<ChatDeviceBundle> devices)
        {
            status = ChatStatus.Unknown;
            devices = Array.Empty<ChatDeviceBundle>();
            if (payload.Length < 3)
            {
                return false;
            }

            ChatStatus parsedStatus = (ChatStatus)payload[0];
            int count = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(1, 2));
            int offset = 3;
            List<ChatDeviceBundle> parsed = new List<ChatDeviceBundle>(count);
            for (int index = 0; index < count; index++)
            {
                if (!TryReadString(payload, ref offset, out string? deviceId) || deviceId == null)
                {
                    return false;
                }

                if (payload.Length - offset < KeyLength + 4 + 4 + KeyLength + SignatureLength + 1)
                {
                    return false;
                }

                byte[] identity = payload.Slice(offset, KeyLength).ToArray();
                offset += KeyLength;
                uint registrationId = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4));
                offset += 4;
                uint signedPrekeyId = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4));
                offset += 4;
                byte[] signedPrekey = payload.Slice(offset, KeyLength).ToArray();
                offset += KeyLength;
                byte[] signature = payload.Slice(offset, SignatureLength).ToArray();
                offset += SignatureLength;
                byte hasOneTime = payload[offset];
                offset++;
                uint? oneTimeId = null;
                byte[]? oneTimePublic = null;
                if (hasOneTime == 1)
                {
                    if (payload.Length - offset < 4 + KeyLength)
                    {
                        return false;
                    }

                    oneTimeId = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(offset, 4));
                    offset += 4;
                    oneTimePublic = payload.Slice(offset, KeyLength).ToArray();
                    offset += KeyLength;
                }
                else if (hasOneTime != 0)
                {
                    return false;
                }

                parsed.Add(new ChatDeviceBundle(deviceId, identity, registrationId, new ChatSignedPrekey(signedPrekeyId, signedPrekey, signature), oneTimeId, oneTimePublic));
            }

            if (offset != payload.Length)
            {
                return false;
            }

            status = parsedStatus;
            devices = parsed;
            return true;
        }

        /// <summary>Reads a Deliver payload written by <see cref="WriteDeliver"/>.</summary>
        /// <param name="payload">The frame payload.</param>
        /// <param name="message">The delivered sealed message.</param>
        /// <returns>True when the payload is well formed.</returns>
        internal static bool TryReadDeliver(ReadOnlySpan<byte> payload, out ChatQueuedMessage? message)
        {
            message = null;
            if (payload.Length < MessageIdLength)
            {
                return false;
            }

            int offset = 0;
            byte[] messageId = payload.Slice(offset, MessageIdLength).ToArray();
            offset += MessageIdLength;
            if (!TryReadString(payload, ref offset, out string? senderUserId)
                || !TryReadString(payload, ref offset, out string? senderDeviceId)
                || senderUserId == null
                || senderDeviceId == null)
            {
                return false;
            }

            if (payload.Length - offset < 8 + CommitmentLength + StampLength)
            {
                return false;
            }

            long serverTimeMs = BinaryPrimitives.ReadInt64BigEndian(payload.Slice(offset, 8));
            offset += 8;
            byte[] commitment = payload.Slice(offset, CommitmentLength).ToArray();
            offset += CommitmentLength;
            byte[] stamp = payload.Slice(offset, StampLength).ToArray();
            offset += StampLength;
            byte[] envelope = payload.Slice(offset).ToArray();
            message = new ChatQueuedMessage(messageId, senderUserId, senderDeviceId, serverTimeMs, commitment, stamp, envelope);
            return true;
        }

        internal static bool TryReadReport(ReadOnlySpan<byte> payload, string reporterUserId, out ChatReport? report)
        {
            report = null;
            int offset = 0;
            if (payload.Length < MessageIdLength)
            {
                return false;
            }

            byte[] messageId = payload.Slice(offset, MessageIdLength).ToArray();
            offset += MessageIdLength;
            if (!TryReadString(payload, ref offset, out string? senderUserId)
                || !TryReadString(payload, ref offset, out string? senderDeviceId)
                || senderUserId == null
                || senderDeviceId == null)
            {
                return false;
            }

            if (payload.Length - offset < 8 + CommitmentLength + StampLength + CommitmentLength)
            {
                return false;
            }

            long serverTimeMs = BinaryPrimitives.ReadInt64BigEndian(payload.Slice(offset, 8));
            offset += 8;
            byte[] commitment = payload.Slice(offset, CommitmentLength).ToArray();
            offset += CommitmentLength;
            byte[] stamp = payload.Slice(offset, StampLength).ToArray();
            offset += StampLength;
            byte[] frankingKey = payload.Slice(offset, CommitmentLength).ToArray();
            offset += CommitmentLength;
            byte[] message = payload.Slice(offset).ToArray();
            report = new ChatReport(reporterUserId, new ChatMessageOrigin(senderUserId, senderDeviceId, messageId, serverTimeMs), commitment, stamp, frankingKey, message);
            return true;
        }

        internal static bool TryReadSend(ReadOnlySpan<byte> payload, out byte[] messageId, out byte[] commitment, out IReadOnlyList<string> recipientIds, out byte[] envelope)
        {
            messageId = Array.Empty<byte>();
            commitment = Array.Empty<byte>();
            recipientIds = Array.Empty<string>();
            envelope = Array.Empty<byte>();
            if (payload.Length < MessageIdLength + CommitmentLength + 1)
            {
                return false;
            }

            int offset = 0;
            byte[] id = payload.Slice(offset, MessageIdLength).ToArray();
            offset += MessageIdLength;
            byte[] commitmentBytes = payload.Slice(offset, CommitmentLength).ToArray();
            offset += CommitmentLength;
            int count = payload[offset];
            offset++;
            List<string> ids = new List<string>(count);
            for (int index = 0; index < count; index++)
            {
                if (!TryReadString(payload, ref offset, out string? deviceId) || deviceId == null)
                {
                    return false;
                }

                ids.Add(deviceId);
            }

            if (offset > payload.Length)
            {
                return false;
            }

            messageId = id;
            commitment = commitmentBytes;
            recipientIds = ids;
            envelope = payload.Slice(offset).ToArray();
            return true;
        }

        internal static bool TryReadString(ReadOnlySpan<byte> payload, ref int offset, out string? value)
        {
            value = null;
            if (offset >= payload.Length)
            {
                return false;
            }

            int length = payload[offset];
            offset++;
            if (length < 1 || length > VoiceProtocol.MaxIdLength || offset + length > payload.Length)
            {
                return false;
            }

            byte[] bytes = payload.Slice(offset, length).ToArray();
            offset += length;
            string text = Encoding.ASCII.GetString(bytes);
            if (!VoiceProtocol.IsValidId(text))
            {
                return false;
            }

            value = text;
            return true;
        }

        /// <summary>Writes a PublishBundle payload, the inverse of <see cref="TryReadBundle"/>.</summary>
        /// <param name="bundle">The public bundle.</param>
        /// <returns>The payload.</returns>
        internal static byte[] WriteBundle(ChatBundle bundle)
        {
            int count = bundle.OneTimePrekeyIds.Count;
            List<byte> buffer = new List<byte>(KeyLength + 4 + 4 + KeyLength + SignatureLength + 2 + (count * (4 + KeyLength)));
            WriteBytes(buffer, bundle.IdentityKey.Span);
            WriteUInt32(buffer, bundle.RegistrationId);
            WriteUInt32(buffer, bundle.SignedPrekeyId);
            WriteBytes(buffer, bundle.SignedPrekey.Span);
            WriteBytes(buffer, bundle.SignedPrekeySignature.Span);
            WriteUInt16(buffer, (ushort)count);
            for (int index = 0; index < count; index++)
            {
                WriteUInt32(buffer, bundle.OneTimePrekeyIds[index]);
                WriteBytes(buffer, bundle.OneTimePrekeyPublicKeys[index]);
            }

            return buffer.ToArray();
        }

        internal static byte[] WriteBundleResult(ChatStatus status, IReadOnlyList<ChatDeviceBundle>? devices)
        {
            int count = devices == null ? 0 : devices.Count;
            List<byte> buffer = new List<byte>(4 + (count * 300));
            buffer.Add((byte)status);
            WriteUInt16(buffer, (ushort)count);
            if (devices != null)
            {
                for (int index = 0; index < devices.Count; index++)
                {
                    ChatDeviceBundle device = devices[index];
                    WriteString(buffer, device.DeviceId);
                    WriteBytes(buffer, device.IdentityKey.Span);
                    WriteUInt32(buffer, device.RegistrationId);
                    WriteUInt32(buffer, device.SignedPrekeyId);
                    WriteBytes(buffer, device.SignedPrekey.Span);
                    WriteBytes(buffer, device.SignedPrekeySignature.Span);
                    ReadOnlyMemory<byte>? oneTime = device.OneTimePrekeyPublic;
                    if (device.OneTimePrekeyId.HasValue && oneTime.HasValue)
                    {
                        buffer.Add(1);
                        WriteUInt32(buffer, device.OneTimePrekeyId.Value);
                        WriteBytes(buffer, oneTime.Value.Span);
                    }
                    else
                    {
                        buffer.Add(0);
                    }
                }
            }

            return buffer.ToArray();
        }

        internal static void WriteBytes(List<byte> buffer, ReadOnlySpan<byte> value)
        {
            for (int index = 0; index < value.Length; index++)
            {
                buffer.Add(value[index]);
            }
        }

        internal static byte[] WriteDeliver(ChatQueuedMessage message)
        {
            List<byte> buffer = new List<byte>(MessageIdLength + 2 + 128 + 2 + 128 + 8 + CommitmentLength + StampLength + message.Envelope.Length);
            WriteBytes(buffer, message.MessageId.Span);
            WriteString(buffer, message.SenderUserId);
            WriteString(buffer, message.SenderDeviceId);
            WriteInt64(buffer, message.ServerTimeMs);
            WriteBytes(buffer, message.Commitment.Span);
            WriteBytes(buffer, message.Stamp.Span);
            WriteBytes(buffer, message.Envelope.Span);
            return buffer.ToArray();
        }

        internal static void WriteInt64(List<byte> buffer, long value)
        {
            ulong raw = (ulong)value;
            for (int shift = 56; shift >= 0; shift -= 8)
            {
                buffer.Add((byte)(raw >> shift));
            }
        }

        internal static byte[] WriteMessageResult(ReadOnlySpan<byte> messageId, ChatStatus status)
        {
            byte[] result = new byte[MessageIdLength + 1];
            messageId.CopyTo(result);
            result[MessageIdLength] = (byte)status;
            return result;
        }

        /// <summary>Writes a Report payload, the inverse of <see cref="TryReadReport"/>.</summary>
        /// <param name="origin">The reported message's origin as delivered.</param>
        /// <param name="commitment">The delivered franking commitment.</param>
        /// <param name="stamp">The delivered server stamp.</param>
        /// <param name="frankingKey">The franking key from the opened content.</param>
        /// <param name="message">The disclosed message bytes.</param>
        /// <returns>The payload.</returns>
        internal static byte[] WriteReport(ChatMessageOrigin origin, ReadOnlySpan<byte> commitment, ReadOnlySpan<byte> stamp, ReadOnlySpan<byte> frankingKey, ReadOnlySpan<byte> message)
        {
            List<byte> buffer = new List<byte>(MessageIdLength + 2 + 256 + 8 + CommitmentLength + StampLength + CommitmentLength + message.Length);
            WriteBytes(buffer, origin.MessageId);
            WriteString(buffer, origin.SenderUserId);
            WriteString(buffer, origin.SenderDeviceId);
            WriteInt64(buffer, origin.ServerTimeMs);
            WriteBytes(buffer, commitment);
            WriteBytes(buffer, stamp);
            WriteBytes(buffer, frankingKey);
            WriteBytes(buffer, message);
            return buffer.ToArray();
        }

        /// <summary>Writes a Send payload, the inverse of <see cref="TryReadSend"/>.</summary>
        /// <param name="messageId">The 16-byte message id.</param>
        /// <param name="commitment">The 32-byte franking commitment.</param>
        /// <param name="recipientIds">The recipient device ids.</param>
        /// <param name="envelope">The sealed envelope.</param>
        /// <returns>The payload.</returns>
        internal static byte[] WriteSend(ReadOnlySpan<byte> messageId, ReadOnlySpan<byte> commitment, IReadOnlyList<string> recipientIds, ReadOnlySpan<byte> envelope)
        {
            List<byte> buffer = new List<byte>(MessageIdLength + CommitmentLength + 1 + (recipientIds.Count * 32) + envelope.Length);
            WriteBytes(buffer, messageId);
            WriteBytes(buffer, commitment);
            buffer.Add((byte)recipientIds.Count);
            for (int index = 0; index < recipientIds.Count; index++)
            {
                WriteString(buffer, recipientIds[index]);
            }

            WriteBytes(buffer, envelope);
            return buffer.ToArray();
        }

        internal static void WriteString(List<byte> buffer, string value)
        {
            buffer.Add((byte)value.Length);
            for (int index = 0; index < value.Length; index++)
            {
                buffer.Add((byte)value[index]);
            }
        }

        internal static void WriteUInt16(List<byte> buffer, ushort value)
        {
            buffer.Add((byte)(value >> 8));
            buffer.Add((byte)value);
        }

        internal static void WriteUInt32(List<byte> buffer, uint value)
        {
            buffer.Add((byte)(value >> 24));
            buffer.Add((byte)(value >> 16));
            buffer.Add((byte)(value >> 8));
            buffer.Add((byte)value);
        }
    }
}

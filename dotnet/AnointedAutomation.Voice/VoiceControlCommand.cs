// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// One command from the host API. Mute, kick, invalidate and allowed sets are decided by the host API (age gate, blocks,
    /// penalties, durable per-room mutes) and applied here within one round trip; the client is never trusted for any of them.
    /// </summary>
    public sealed class VoiceControlCommand
    {
        private static readonly string[] Empty = new string[0];

        /// <summary>Creates a command.</summary>
        public VoiceControlCommand(VoiceControlOp op, string roomId, string userId, IReadOnlyList<string>? add, IReadOnlyList<string>? remove)
        {
            Op = op;
            RoomId = roomId;
            UserId = userId;
            Add = add == null ? Empty : add;
            Remove = remove == null ? Empty : remove;
        }

        /// <summary>Speakers to set (SetAllowed) or add (ChangeAllowed).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> Add { get; }

        /// <summary>The operation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public VoiceControlOp Op { get; }

        /// <summary>Speakers to remove (ChangeAllowed).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> Remove { get; }

        /// <summary>The room (empty for <see cref="VoiceControlOp.Invalidate"/>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string RoomId { get; }

        /// <summary>The listener for allowed-set ops, otherwise the target user.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string UserId { get; }

        /// <summary>Add and remove speakers.</summary>
        public static VoiceControlCommand ChangeAllowed(string roomId, string listenerId, IReadOnlyList<string>? add, IReadOnlyList<string>? remove) { return new VoiceControlCommand(VoiceControlOp.ChangeAllowed, roomId, listenerId, add, remove); }
        /// <summary>Close a room.</summary>
        public static VoiceControlCommand CloseRoom(string roomId) { return new VoiceControlCommand(VoiceControlOp.CloseRoom, roomId, string.Empty, null, null); }
        /// <summary>Invalidate every session of a user.</summary>
        public static VoiceControlCommand Invalidate(string userId) { return new VoiceControlCommand(VoiceControlOp.Invalidate, string.Empty, userId, null, null); }
        /// <summary>Kick a user from a room.</summary>
        public static VoiceControlCommand Kick(string roomId, string userId) { return new VoiceControlCommand(VoiceControlOp.Kick, roomId, userId, null, null); }
        /// <summary>Mute a user in a room.</summary>
        public static VoiceControlCommand Mute(string roomId, string userId) { return new VoiceControlCommand(VoiceControlOp.Mute, roomId, userId, null, null); }
        /// <summary>Replace a listener's allowed set.</summary>
        public static VoiceControlCommand SetAllowed(string roomId, string listenerId, IReadOnlyList<string> speakerIds) { return new VoiceControlCommand(VoiceControlOp.SetAllowed, roomId, listenerId, speakerIds, null); }
        /// <summary>Unmute a user in a room.</summary>
        public static VoiceControlCommand Unmute(string roomId, string userId) { return new VoiceControlCommand(VoiceControlOp.Unmute, roomId, userId, null, null); }
    }

    /// <summary>
    /// Binary encoding of a control command: [op: 1][room: str][user: str][add count: 2][str...][remove count: 2][str...],
    /// where str is [length: 1][ASCII]. Decoding validates every field and never throws.
    /// </summary>
    public static class VoiceControlCodec
    {
        /// <summary>Most ids in one add or remove list.</summary>
        public const int MaxIdsPerList = 256;

        /// <summary>Encodes a command. Throws on invalid ids or lists (a host API bug, so fail fast).</summary>
        public static byte[] Encode(VoiceControlCommand command)
        {
            if (!HasValidShape(command))
            {
                throw new ArgumentException("Invalid voice control command.", nameof(command));
            }
            int size = 1 + 1 + command.RoomId.Length + 1 + command.UserId.Length + 2 + 2;
            for (int i = 0; i < command.Add.Count; i++) { size += 1 + command.Add[i].Length; }
            for (int i = 0; i < command.Remove.Count; i++) { size += 1 + command.Remove[i].Length; }
            if (size > VoiceProtocol.MaxPayload)
            {
                throw new ArgumentException("Voice control command is larger than one frame.", nameof(command));
            }
            byte[] payload = new byte[size];
            int offset = 0;
            payload[offset++] = (byte)command.Op;
            offset = WriteString(payload, offset, command.RoomId);
            offset = WriteString(payload, offset, command.UserId);
            offset = WriteList(payload, offset, command.Add);
            WriteList(payload, offset, command.Remove);
            return payload;
        }

        /// <summary>Decodes and validates a command payload. Returns false on any malformed or invalid field.</summary>
        public static bool TryDecode(ReadOnlySpan<byte> payload, [NotNullWhen(true)] out VoiceControlCommand? command)
        {
            command = null;
            int offset = 0;
            if (payload.Length < 1)
            {
                return false;
            }
            byte opByte = payload[offset++];
            if (!Enum.IsDefined(typeof(VoiceControlOp), opByte) || opByte == (byte)VoiceControlOp.Unknown)
            {
                return false;
            }
            string? room;
            string? user;
            if (!TryReadString(payload, ref offset, out room) || !TryReadString(payload, ref offset, out user))
            {
                return false;
            }
            string[]? add;
            string[]? remove;
            if (!TryReadList(payload, ref offset, out add) || !TryReadList(payload, ref offset, out remove) || offset != payload.Length)
            {
                return false;
            }
            VoiceControlCommand decoded = new VoiceControlCommand((VoiceControlOp)opByte, room, user, add, remove);
            if (!HasValidShape(decoded))
            {
                return false;
            }
            command = decoded;
            return true;
        }

        private static bool HasValidIds(IReadOnlyList<string> ids)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (!VoiceProtocol.IsValidId(ids[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool HasValidLists(VoiceControlCommand command)
        {
            bool takesAdd = command.Op == VoiceControlOp.SetAllowed || command.Op == VoiceControlOp.ChangeAllowed;
            bool takesRemove = command.Op == VoiceControlOp.ChangeAllowed;
            if ((!takesAdd && command.Add.Count != 0) || (!takesRemove && command.Remove.Count != 0))
            {
                return false;
            }
            if (command.Add.Count > MaxIdsPerList || command.Remove.Count > MaxIdsPerList)
            {
                return false;
            }
            return true;
        }

        private static bool HasValidShape(VoiceControlCommand command)
        {
            if (command == null || command.RoomId == null || command.UserId == null)
            {
                return false;
            }
            bool needsRoom = command.Op != VoiceControlOp.Invalidate;
            bool needsUser = command.Op != VoiceControlOp.CloseRoom;
            if (needsRoom ? !VoiceProtocol.IsValidId(command.RoomId) : command.RoomId.Length != 0)
            {
                return false;
            }
            if (needsUser ? !VoiceProtocol.IsValidId(command.UserId) : command.UserId.Length != 0)
            {
                return false;
            }
            return HasValidLists(command) && HasValidIds(command.Add) && HasValidIds(command.Remove);
        }

        private static bool TryReadList(ReadOnlySpan<byte> payload, ref int offset, [NotNullWhen(true)] out string[]? values)
        {
            values = null;
            if (offset + 2 > payload.Length)
            {
                return false;
            }
            int count = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(offset, 2));
            offset += 2;
            if (count > MaxIdsPerList)
            {
                return false;
            }
            string[] list = new string[count];
            for (int i = 0; i < count; i++)
            {
                string? item;
                if (!TryReadString(payload, ref offset, out item))
                {
                    return false;
                }
                list[i] = item;
            }
            values = list;
            return true;
        }

        private static bool TryReadString(ReadOnlySpan<byte> payload, ref int offset, [NotNullWhen(true)] out string? value)
        {
            value = null;
            if (offset >= payload.Length)
            {
                return false;
            }
            int length = payload[offset++];
            if (length > VoiceProtocol.MaxIdLength || offset + length > payload.Length)
            {
                return false;
            }
            value = Encoding.ASCII.GetString(payload.Slice(offset, length));
            offset += length;
            return true;
        }

        private static int WriteList(byte[] buffer, int offset, IReadOnlyList<string> values)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)values.Count);
            offset += 2;
            for (int i = 0; i < values.Count; i++)
            {
                offset = WriteString(buffer, offset, values[i]);
            }
            return offset;
        }

        private static int WriteString(byte[] buffer, int offset, string value)
        {
            buffer[offset++] = (byte)value.Length;
            Encoding.ASCII.GetBytes(value, 0, value.Length, buffer, offset);
            return offset + value.Length;
        }
    }
}

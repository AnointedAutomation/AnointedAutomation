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

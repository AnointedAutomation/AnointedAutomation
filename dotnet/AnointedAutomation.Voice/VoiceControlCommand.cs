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
}

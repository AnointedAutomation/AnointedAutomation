// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{

    internal sealed class FakeConnection : IVoiceConnection
    {
        private readonly string _roomId;
        private Action? _onFirstRoomIdRead;

        public FakeConnection(string userId, string roomId)
        {
            UserId = userId;
            _roomId = roomId;
        }

        /// <summary>
        /// Runs once on the first RoomId read. VoiceRegistry.Admit reads RoomId after its invalidation check and before
        /// Attach, so this forces an Invalidate into exactly that window, deterministically.
        /// </summary>
        public FakeConnection(string userId, string roomId, Action onFirstRoomIdRead) : this(userId, roomId)
        {
            _onFirstRoomIdRead = onFirstRoomIdRead;
        }
        public VoiceCloseReason ClosedWith { get; private set; }

        public long ConnectionId { get; set; }
        public List<byte[]> Frames { get; } = new List<byte[]>();
        public List<byte[]> MediaFrames { get; } = new List<byte[]>();

        public string RoomId
        {
            get
            {
                Action? hook = _onFirstRoomIdRead;
                _onFirstRoomIdRead = null;
                if (hook != null)
                {
                    hook();
                }
                return _roomId;
            }
        }
        public string UserId { get; }

        public void Close(VoiceCloseReason reason)
        {
            if (ClosedWith == VoiceCloseReason.None)
            {
                ClosedWith = reason;
            }
        }

        public int Enqueue(byte[] frame)
        {
            Frames.Add(frame);
            return 0;
        }

        public int EnqueueMedia(byte[] frame)
        {
            MediaFrames.Add(frame);
            return 0;
        }
    }
}


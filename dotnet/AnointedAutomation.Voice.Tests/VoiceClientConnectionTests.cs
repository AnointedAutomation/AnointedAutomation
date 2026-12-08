// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>A stream whose reads wait until cancelled (or fail on demand) and whose writes are swallowed.</summary>
    internal sealed class StallingStream : Stream
    {
        private readonly Exception? _readFailure;

        public StallingStream(Exception? readFailure)
        {
            _readFailure = readFailure;
        }

        public bool Disposed { get; private set; }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_readFailure != null)
            {
                await Task.Yield();
                throw _readFailure;
            }
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            return 0;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return true; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { }
    }

    /// <summary>A stream whose reads stall until cancelled and whose every write throws, to model a failed or timed-out send.</summary>
    internal sealed class WriteThrowingStream : Stream
    {
        public bool Disposed { get; private set; }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            return 0;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            throw new IOException("write failed");
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return true; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new IOException("write failed"); }
    }

    /// <summary>The read-loop cancellation path: an expected close, never a fault, always cleaned up.</summary>
    public sealed class VoiceClientConnectionTests
    {
        private static VoiceClientConnection NewConnection(StallingStream stream, VoiceServerOptions options, VoiceRegistry registry, string userId, string roomId, out VoiceRoom room)
        {
            VoiceClientConnection connection = new VoiceClientConnection(7, new VoiceToken(userId, roomId, 1, 2), stream, options, new VoiceMetrics());
            VoiceCloseReason reject;
            VoiceRoom? admitted = registry.Admit(connection, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), out reject);
            Assert.NotNull(admitted);
            room = admitted;
            return connection;
        }

        private static async Task<List<LogMessage>> RunCollectingLogs(Func<Task> body)
        {
            List<LogMessage> logs = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (logs)
                {
                    logs.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                await body();
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
            lock (logs)
            {
                return new List<LogMessage>(logs);
            }
        }

        [Fact]
        public async Task CloseFromOutside_EndsLoopCleanly_LogsOneWarningWithoutStack_AndLeavesRoom()
        {
            // LogMessage.LogAdded is static and other test classes run in parallel, so each test uses ids no other test shares.
            string userId = "user-" + Guid.NewGuid().ToString("N");
            string roomId = "room-" + Guid.NewGuid().ToString("N");
            VoiceServerOptions options = new VoiceServerOptions();
            VoiceRegistry registry = new VoiceRegistry(options, new VoiceMetrics());
            StallingStream stream = new StallingStream(null);
            VoiceRoom room;
            VoiceClientConnection connection = NewConnection(stream, options, registry, userId, roomId, out room);

            List<LogMessage> logs = await RunCollectingLogs(async () =>
            {
                Task run = connection.RunAsync(room, registry);
                await Task.Delay(100);
                connection.Close(VoiceCloseReason.Kicked);
                await run.WaitAsync(TimeSpan.FromSeconds(5));
            });

            Assert.Equal(VoiceCloseReason.Kicked, connection.CloseReason);
            Assert.True(stream.Disposed);
            Assert.Equal(0, room.MemberCount);
            List<LogMessage> ended = logs.FindAll(l => l.Message != null && l.Message.Contains("Voice read loop ended") && l.Properties != null && l.Properties.Contains(userId) && l.Properties.Contains(roomId));
            Assert.Single(ended);
            Assert.Equal(MessageType.Warning, ended[0].messageType);
            Assert.Null(ended[0].ExceptionType);
            Assert.DoesNotContain("OperationCanceledException", ended[0].Message);
        }

        [Fact]
        public async Task IdleTimeout_ClosesWithIdleReason_AndLeavesRoom()
        {
            string userId = "user-" + Guid.NewGuid().ToString("N");
            string roomId = "room-" + Guid.NewGuid().ToString("N");
            VoiceServerOptions options = new VoiceServerOptions();
            options.IdleTimeout = TimeSpan.FromMilliseconds(100);
            VoiceRegistry registry = new VoiceRegistry(options, new VoiceMetrics());
            StallingStream stream = new StallingStream(null);
            VoiceRoom room;
            VoiceClientConnection connection = NewConnection(stream, options, registry, userId, roomId, out room);

            await connection.RunAsync(room, registry).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(VoiceCloseReason.IdleTimeout, connection.CloseReason);
            Assert.True(stream.Disposed);
            Assert.Equal(0, room.MemberCount);
        }

        [Fact]
        public async Task UnexpectedReadFailure_StillDisposesStream_AndLeavesRoom()
        {
            string userId = "user-" + Guid.NewGuid().ToString("N");
            string roomId = "room-" + Guid.NewGuid().ToString("N");
            VoiceServerOptions options = new VoiceServerOptions();
            VoiceRegistry registry = new VoiceRegistry(options, new VoiceMetrics());
            StallingStream stream = new StallingStream(new InvalidOperationException("boom"));
            VoiceRoom room;
            VoiceClientConnection connection = NewConnection(stream, options, registry, userId, roomId, out room);

            await Assert.ThrowsAsync<InvalidOperationException>(() => connection.RunAsync(room, registry).WaitAsync(TimeSpan.FromSeconds(5)));

            Assert.True(stream.Disposed);
            Assert.Equal(0, room.MemberCount);
        }

        /// <summary>
        /// A send that throws before it completes must not add to BytesOut: the write loop counts bytes only after the
        /// awaited WriteAsync returns, so a failed or timed-out write never inflates the egress gauge. Proves the fix for
        /// the earlier count that ran before the write and overstated egress on a failed send.
        /// </summary>
        [Fact]
        public async Task BytesOut_IsNotCountedWhenTheWriteFails()
        {
            // Arrange: a connection whose stream throws on every write, with one frame queued to send.
            string userId = "user-" + Guid.NewGuid().ToString("N");
            string roomId = "room-" + Guid.NewGuid().ToString("N");
            VoiceServerOptions options = new VoiceServerOptions();
            VoiceMetrics metrics = new VoiceMetrics();
            VoiceRegistry registry = new VoiceRegistry(options, new VoiceMetrics());
            WriteThrowingStream stream = new WriteThrowingStream();
            VoiceClientConnection connection = new VoiceClientConnection(7, new VoiceToken(userId, roomId, 1, 2), stream, options, metrics);
            VoiceCloseReason reject;
            VoiceRoom? room = registry.Admit(connection, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), out reject);
            Assert.NotNull(room);
            connection.Enqueue(new byte[64]);

            // Act: run the connection until the failing write ends it.
            await connection.RunAsync(room!, registry).WaitAsync(TimeSpan.FromSeconds(5));

            // Assert: the failed write left the egress gauge at zero and still disposed the stream.
            Assert.Equal(0, metrics.BytesOut);
            Assert.True(stream.Disposed);
        }
    }
}

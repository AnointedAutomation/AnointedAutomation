// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.ETL
{
    /// <summary>Wraps a stream and fails once more than the expected number of bytes is read, protecting against a size-changing source.</summary>
    internal sealed class LimitedReadStream : Stream
    {
        private readonly Stream _inner;
        private readonly long _maxBytes;
        private readonly string _path;
        private long _read;

        /// <summary>Creates the wrapper.</summary>
        /// <param name="inner">The inner stream.</param>
        /// <param name="maxBytes">The maximum bytes allowed.</param>
        /// <param name="path">The path used in error messages.</param>
        public LimitedReadStream(Stream inner, long maxBytes, string path)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _maxBytes = maxBytes;
            _path = path ?? string.Empty;
        }

        /// <summary>Gets whether the underlying stream can read.</summary>
        public override bool CanRead
        {
            get { return _inner.CanRead; }
        }

        /// <summary>Gets whether the underlying stream can seek.</summary>
        public override bool CanSeek
        {
            get { return _inner.CanSeek; }
        }

        /// <summary>Gets whether the underlying stream can write.</summary>
        public override bool CanWrite
        {
            get { return _inner.CanWrite; }
        }

        /// <summary>Gets the underlying length when it can be sought.</summary>
        public override long Length
        {
            get { return _inner.Length; }
        }

        /// <summary>Gets the current position.</summary>
        public override long Position
        {
            get { return _inner.Position; }
            set { _inner.Position = value; }
        }

        /// <summary>Reads at most the remaining budget.</summary>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="offset">The buffer offset.</param>
        /// <param name="count">The number of bytes to read.</param>
        /// <returns>The number of bytes read.</returns>
        public override int Read(byte[] buffer, int offset, int count)
        {
            long remaining = _maxBytes - _read;
            if (remaining <= 0)
            {
                throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the configured size limit: " + _path);
            }

            int allowed = count < remaining ? count : (int)remaining;
            int read = _inner.Read(buffer, offset, allowed);
            _read += read;
            if (_read > _maxBytes)
            {
                throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the configured size limit: " + _path);
            }

            return read;
        }

        /// <summary>Reads asynchronously within the remaining budget.</summary>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="offset">The buffer offset.</param>
        /// <param name="count">The number of bytes to read.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The number of bytes read.</returns>
        public override async System.Threading.Tasks.Task<int> ReadAsync(byte[] buffer, int offset, int count, System.Threading.CancellationToken cancellationToken)
        {
            long remaining = _maxBytes - _read;
            if (remaining <= 0)
            {
                throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the configured size limit: " + _path);
            }

            int allowed = count < remaining ? count : (int)remaining;
            int read = await _inner.ReadAsync(buffer, offset, allowed, cancellationToken).ConfigureAwait(false);
            _read += read;
            if (_read > _maxBytes)
            {
                throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the configured size limit: " + _path);
            }

            return read;
        }

        /// <summary>Reads a single byte within the remaining budget.</summary>
        /// <returns>The byte, or -1 at end of stream.</returns>
        public override int ReadByte()
        {
            long remaining = _maxBytes - _read;
            if (remaining <= 0)
            {
                throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the configured size limit: " + _path);
            }

            int value = _inner.ReadByte();
            if (value >= 0)
            {
                _read++;
            }

            return value;
        }

        /// <summary>Forwards seeks to the underlying stream.</summary>
        /// <param name="offset">The offset.</param>
        /// <param name="origin">The origin.</param>
        /// <returns>The new position.</returns>
        public override long Seek(long offset, SeekOrigin origin)
        {
            long position = _inner.Seek(offset, origin);
            _read = position < 0 ? 0 : position;
            return position;
        }

        /// <summary>Forwards setting the position.</summary>
        /// <param name="value">The position.</param>
        public override void SetLength(long value)
        {
            _inner.SetLength(value);
        }

        /// <summary>Forwards writes to the underlying stream.</summary>
        /// <param name="buffer">The buffer.</param>
        /// <param name="offset">The offset.</param>
        /// <param name="count">The count.</param>
        public override void Write(byte[] buffer, int offset, int count)
        {
            _inner.Write(buffer, offset, count);
        }

        /// <summary>Forwards asynchronous writes.</summary>
        /// <param name="buffer">The buffer.</param>
        /// <param name="offset">The offset.</param>
        /// <param name="count">The count.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The task.</returns>
        public override System.Threading.Tasks.Task WriteAsync(byte[] buffer, int offset, int count, System.Threading.CancellationToken cancellationToken)
        {
            return _inner.WriteAsync(buffer, offset, count, cancellationToken);
        }

        /// <summary>Forwards flushing.</summary>
        public override void Flush()
        {
            _inner.Flush();
        }

        /// <summary>Forwards asynchronous flushing.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The task.</returns>
        public override System.Threading.Tasks.Task FlushAsync(System.Threading.CancellationToken cancellationToken)
        {
            return _inner.FlushAsync(cancellationToken);
        }

        /// <summary>Disposes the inner stream.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
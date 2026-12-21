// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.AiUseGuard.Audit
{
    /// <summary>
    /// Appends each audit entry to a caller-supplied stream as one JSON object per line, so the log is a stream a person
    /// can read and a program can add to without reading the whole file. The stream belongs to the caller: this sink
    /// never closes it, so the caller chooses the file, its rotation and its disposal. Each entry is flushed before the
    /// write returns, and writes take turns, so two calls never mix their bytes on one line.
    /// </summary>
    public sealed class JsonLinesAuditSink : IRedactionAuditSink
    {
        private static readonly LogSource Log = LogMessage.For<JsonLinesAuditSink>();
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

        private readonly Stream _stream;

        /// <summary>Creates a sink over a stream the caller owns.</summary>
        /// <param name="stream">The writable stream to append to. Not null; not closed or disposed by this sink.</param>
        /// <exception cref="ArgumentNullException"><paramref name="stream"/> is null.</exception>
        /// <exception cref="ArgumentException">The stream cannot write.</exception>
        public JsonLinesAuditSink(Stream stream)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }
            if (!stream.CanWrite)
            {
                throw new ArgumentException("A JSON Lines audit sink needs a writable stream.", nameof(stream));
            }

            _stream = stream;
        }

        /// <summary>Writes one entry as one UTF-8 JSON line and flushes it.</summary>
        /// <param name="entry">The entry to write. Not null.</param>
        /// <param name="ct">Cancels the write.</param>
        /// <returns>A task that completes when the line has been flushed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is null.</exception>
        /// <exception cref="IOException">The stream refused the write; the failure is logged, then thrown.</exception>
        /// <exception cref="ObjectDisposedException">The stream is closed; the failure is logged, then thrown.</exception>
        public async Task WriteAsync(AuditEntry entry, CancellationToken ct)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            await _gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                byte[] line = Encoding.UTF8.GetBytes(entry.ToJsonLine() + "\n");
                await _stream.WriteAsync(line, 0, line.Length, ct).ConfigureAwait(false);
                await _stream.FlushAsync(ct).ConfigureAwait(false);
            }
            catch (IOException ex)
            {
                Log.Error("Audit sink write failed", ex, new (string Key, object? Value)[] { ("correlationId", entry.CorrelationId) });
                throw;
            }
            catch (ObjectDisposedException ex)
            {
                Log.Error("Audit sink write failed", ex, new (string Key, object? Value)[] { ("correlationId", entry.CorrelationId) });
                throw;
            }
            finally
            {
                _gate.Release();
            }
        }
    }
}

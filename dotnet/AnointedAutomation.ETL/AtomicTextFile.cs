// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Writes one atomic text artifact through a temporary file that is moved on completion.</summary>
    internal sealed class AtomicTextFile
    {
        private readonly Encoding _encoding;
        private readonly string _path;
        private bool _completed;
        private string? _tempPath;
        private StreamWriter? _writer;

        internal AtomicTextFile(string path, Encoding encoding)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _encoding = encoding ?? throw new ArgumentNullException(nameof(encoding));
        }

        internal TextWriter Writer => _writer ?? throw new InvalidOperationException("Target not prepared.");

        internal async Task AbortAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) { throw new OperationCanceledException(cancellationToken); }
            if (_writer != null)
            {
                await _writer.DisposeAsync().ConfigureAwait(false);
                _writer = null;
            }
            if (_tempPath != null && File.Exists(_tempPath))
            {
                File.Delete(_tempPath);
            }
            await Task.CompletedTask.ConfigureAwait(false);
        }

        internal async Task CompleteAsync(CancellationToken cancellationToken)
        {
            if (_writer != null)
            {
                await _writer.FlushAsync(cancellationToken).ConfigureAwait(false);
                await _writer.DisposeAsync().ConfigureAwait(false);
                _writer = null;
            }
            if (_tempPath != null && !_completed)
            {
                File.Move(_tempPath, _path, overwrite: true);
                _completed = true;
            }
        }

        internal async ValueTask DisposeAsync()
        {
            if (!_completed)
            {
                await AbortAsync(CancellationToken.None).ConfigureAwait(false);
            }
            else if (_writer != null)
            {
                await _writer.DisposeAsync().ConfigureAwait(false);
            }
        }

        internal async Task FlushAsync(CancellationToken cancellationToken)
        {
            if (_writer != null)
            {
                await _writer.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        internal Task PrepareAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_writer != null) { throw new InvalidOperationException("Target already prepared."); }
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
            _tempPath = _path + ".tmp." + Guid.NewGuid().ToString("N");
            FileStream stream = new FileStream(_tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            _writer = new StreamWriter(stream, _encoding);
            return Task.CompletedTask;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Shutdown can start from the reader, writer or server. The first caller owns cancellation and
    /// releases the source after the callbacks finish. Other loops can still read the cached token.
    /// </summary>
    internal sealed class RelayLifetime : IDisposable
    {
        private CancellationTokenSource? _source;

        internal RelayLifetime(CancellationToken parent = default)
        {
            _source = parent.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(parent)
                : new CancellationTokenSource();
            Token = _source.Token;
        }

        internal CancellationToken Token { get; }

        public void Dispose()
        {
            using CancellationTokenSource? source = Interlocked.Exchange(ref _source, null);
            if (source != null)
            {
                source.Cancel();
            }
        }

        internal async Task StopAsync()
        {
            using CancellationTokenSource? source = Interlocked.Exchange(ref _source, null);
            if (source != null)
            {
                await source.CancelAsync().ConfigureAwait(false);
            }
        }
    }
}

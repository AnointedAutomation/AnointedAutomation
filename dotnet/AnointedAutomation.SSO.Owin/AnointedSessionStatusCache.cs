// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using System;
using System.Linq;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{

    /// <summary>
    /// The state <see cref="AnointedSessionStatusClient"/> shares across requests (registered as a singleton):
    /// the machine token and the cached answers.
    /// </summary>
    public partial class AnointedSessionStatusCache
    {
        /// <summary>How long one logged fail-open warning covers; the rest in that window are counted, not logged.</summary>
        internal static readonly TimeSpan FailureLogWindow = TimeSpan.FromMinutes(5);

        private readonly ConcurrentDictionary<string, CachedAnswer> _answers = new ConcurrentDictionary<string, CachedAnswer>(StringComparer.Ordinal);

        private readonly object _failureLogGate = new object();

        private DateTimeOffset _failureLogWindowStart = DateTimeOffset.MinValue;

        private int _suppressedFailureLogs;

        /// <summary>The current machine token, or null.</summary>
        internal string? MachineToken { get; set; }

        /// <summary>When the current machine token must be re-exchanged.</summary>
        internal DateTimeOffset MachineTokenRefreshAt { get; set; }

        /// <summary>Serializes machine token exchanges.</summary>
        internal SemaphoreSlim TokenGate { get; } = new SemaphoreSlim(1, 1);

        /// <summary>Reads a cached answer that has not expired.</summary>
        /// <param name="key">The (grant, userId) key.</param>
        /// <param name="now">The current time.</param>
        /// <returns>The live answer, or null when none is cached.</returns>
        internal AnointedSessionCheck? GetAnswer(string key, DateTimeOffset now)
        {
            if (_answers.TryGetValue(key, out CachedAnswer entry) && now < entry.ExpiresAt)
            {
                return entry.Answer;
            }
            return null;
        }

        /// <summary>Stores an answer and prunes expired ones.</summary>
        /// <param name="key">The (grant, userId) key.</param>
        /// <param name="answer">The Active or Ended answer.</param>
        /// <param name="now">The current time.</param>
        /// <param name="lifetime">How long the answer is reused.</param>
        internal void SetAnswer(string key, AnointedSessionCheck answer, DateTimeOffset now, TimeSpan lifetime)
        {
            foreach (KeyValuePair<string, CachedAnswer> entry in _answers)
            {
                if (entry.Value.ExpiresAt <= now)
                {
                    ((ICollection<KeyValuePair<string, CachedAnswer>>)_answers).Remove(entry);
                }
            }
            _answers[key] = new CachedAnswer(answer, now + lifetime);
        }

        /// <summary>A cached answer and its expiry.</summary>
        private sealed class CachedAnswer
        {
            /// <summary>Creates the entry.</summary>
            /// <param name="answer">The answer.</param>
            /// <param name="expiresAt">Its expiry.</param>
            public CachedAnswer(AnointedSessionCheck answer, DateTimeOffset expiresAt)
            {
                Answer = answer;
                ExpiresAt = expiresAt;
            }

            /// <summary>The answer.</summary>
            public AnointedSessionCheck Answer { get; }

            /// <summary>When it expires.</summary>
            public DateTimeOffset ExpiresAt { get; }
        }
        /// <summary>
        /// True for the first fail-open failure in a window (log it as a Warning); false for the rest (counted).
        /// </summary>
        /// <param name="now">The current time.</param>
        /// <param name="suppressedBefore">On true: how many failures were not logged in the previous window.</param>
        /// <returns>True to log at Warning.</returns>
        internal bool TryStartFailureLogWindow(DateTimeOffset now, out int suppressedBefore)
        {
            lock (_failureLogGate)
            {
                if (now - _failureLogWindowStart >= FailureLogWindow)
                {
                    suppressedBefore = _suppressedFailureLogs;
                    _suppressedFailureLogs = 0;
                    _failureLogWindowStart = now;
                    return true;
                }
                _suppressedFailureLogs++;
                suppressedBefore = 0;
                return false;
            }
        }
    }
}

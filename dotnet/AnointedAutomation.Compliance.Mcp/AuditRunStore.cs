// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>
    /// Stores completed audit runs in memory with explicit server-minted references, expiry and bounded capacity.
    /// </summary>
    internal sealed class AuditRunStore : IDisposable
    {
        private readonly int maxStoredRuns;
        private readonly TimeSpan ttl;
        private readonly Timer cleanupTimer;
        private readonly object gate = new object();
        private readonly List<StoredRun> runs = new List<StoredRun>();
        private int activeRuns;

        /// <summary>Creates a store.</summary>
        /// <param name="maxStoredRuns">Maximum retained runs.</param>
        /// <param name="ttl">Retention period.</param>
        public AuditRunStore(int maxStoredRuns, TimeSpan ttl)
        {
            if (maxStoredRuns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStoredRuns));
            }
            if (ttl <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(ttl));
            }

            this.maxStoredRuns = maxStoredRuns;
            this.ttl = ttl;
            TimeSpan interval = ttl < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : ttl;
            cleanupTimer = new Timer(_ => RemoveExpired(), null, interval, interval);
        }

        /// <summary>Gets active run count.</summary>
        public int ActiveRuns
        {
            get { lock (gate) { return activeRuns; } }
        }

        /// <summary>Marks a reservation complete without storing a result.</summary>
        /// <param name="runRef">Run reference.</param>
        public void Abandon(string runRef)
        {
            lock (gate)
            {
                StoredRun? run = runs.FirstOrDefault(item => string.Equals(item.RunRef, runRef, StringComparison.Ordinal));
                if (run == null)
                {
                    return;
                }
                runs.Remove(run);
                if (activeRuns > 0)
                {
                    activeRuns--;
                }
            }
        }

        /// <summary>Stops the scheduled retention cleanup.</summary>
        public void Dispose()
        {
            cleanupTimer.Dispose();
        }

        /// <summary>Creates a run handle and reserves concurrency/capacity.</summary>
        /// <param name="maxConcurrentRuns">Concurrency limit.</param>
        /// <param name="root">Approved root for the run.</param>
        /// <param name="requestedPath">Requested path.</param>
        /// <param name="now">Current time.</param>
        /// <param name="runRef">The minted reference.</param>
        /// <param name="error">Error message.</param>
        /// <returns>True when reserved.</returns>
        public bool TryBegin(int maxConcurrentRuns, string root, string requestedPath, DateTimeOffset now, out string runRef, out string error)
        {
            runRef = string.Empty;
            error = string.Empty;
            lock (gate)
            {
                Cleanup(now);
                if (activeRuns >= maxConcurrentRuns)
                {
                    error = "The audit concurrency limit has been reached.";
                    return false;
                }
                if (runs.Count >= maxStoredRuns)
                {
                    error = "The audit run store is full.";
                    return false;
                }

                runRef = "run_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
                runs.Add(new StoredRun(runRef, root, requestedPath, now.Add(ttl)));
                activeRuns++;
                return true;
            }
        }

        /// <summary>Stores a completed result.</summary>
        /// <param name="runRef">Run reference.</param>
        /// <param name="result">Audit result.</param>
        /// <param name="now">Current time.</param>
        /// <param name="error">Error.</param>
        /// <returns>True when stored.</returns>
        public bool TryComplete(string runRef, AuditResult result, DateTimeOffset now, out string error)
        {
            error = string.Empty;
            if (result == null)
            {
                error = "The audit result is missing.";
                return false;
            }

            lock (gate)
            {
                Cleanup(now);
                StoredRun? run = runs.FirstOrDefault(item => string.Equals(item.RunRef, runRef, StringComparison.Ordinal));
                if (run == null)
                {
                    error = "The run reference is unknown or expired.";
                    return false;
                }
                if (run.Completed)
                {
                    error = "The run reference has already been completed.";
                    return false;
                }

                run.Result = result;
                run.Completed = true;
                run.ExpiresAt = now.Add(ttl);
                if (activeRuns > 0)
                {
                    activeRuns--;
                }
                return true;
            }
        }

        /// <summary>Gets a stored run by explicit reference.</summary>
        /// <param name="runRef">Run reference.</param>
        /// <param name="now">Current time.</param>
        /// <param name="run">Stored run.</param>
        /// <param name="error">Error.</param>
        /// <returns>True when found and valid.</returns>
        public bool TryGet(string? runRef, DateTimeOffset now, out StoredRun? run, out string error)
        {
            run = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(runRef))
            {
                error = "A run reference is required.";
                return false;
            }

            lock (gate)
            {
                Cleanup(now);
                StoredRun? found = runs.FirstOrDefault(item => string.Equals(item.RunRef, runRef, StringComparison.Ordinal));
                if (found == null)
                {
                    error = "The run reference is unknown or expired.";
                    return false;
                }
                if (!found.Completed || found.Result == null)
                {
                    error = "The run is not complete.";
                    return false;
                }
                if (found.ExpiresAt <= now)
                {
                    runs.Remove(found);
                    error = "The run reference is expired.";
                    return false;
                }

                run = found;
                return true;
            }
        }

        private void Cleanup(DateTimeOffset now)
        {
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                StoredRun run = runs[i];
                if (run.ExpiresAt <= now)
                {
                    if (!run.Completed && activeRuns > 0)
                    {
                        activeRuns--;
                    }
                    runs.RemoveAt(i);
                }
            }

            while (runs.Count > maxStoredRuns)
            {
                int index = runs.FindIndex(item => item.Completed);
                if (index < 0)
                {
                    break;
                }
                runs.RemoveAt(index);
            }
        }

        private void RemoveExpired()
        {
            lock (gate)
            {
                Cleanup(DateTimeOffset.UtcNow);
            }
        }

        /// <summary>A stored run record.</summary>
        internal sealed class StoredRun
        {
            /// <summary>Creates a record.</summary>
            public StoredRun(string runRef, string root, string requestedPath, DateTimeOffset expiresAt)
            {
                RunRef = runRef;
                Root = root;
                RequestedPath = requestedPath;
                ExpiresAt = expiresAt;
            }

            /// <summary>Whether the run completed.</summary>
            public bool Completed { get; set; }

            /// <summary>Expiry.</summary>
            public DateTimeOffset ExpiresAt { get; set; }

            /// <summary>Requested path.</summary>
            public string RequestedPath { get; }

            /// <summary>Result.</summary>
            public AuditResult? Result { get; set; }

            /// <summary>Approved root.</summary>
            public string Root { get; }

            /// <summary>Server-minted reference.</summary>
            public string RunRef { get; }
        }
    }
}

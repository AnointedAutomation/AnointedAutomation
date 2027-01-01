// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// One summary produced by <see cref="LogStoreThrottle"/> for a key that suppressed entries.
    /// </summary>
    public sealed class LogStoreThrottleSummary
    {
        /// <summary>Creates a summary of suppressed entries.</summary>
        /// <param name="category">The category of the entries.</param>
        /// <param name="level">The level of the entries.</param>
        /// <param name="suppressed">How many were suppressed.</param>
        /// <param name="text">The readable summary.</param>
        internal LogStoreThrottleSummary(string category, MessageType level, int suppressed, string text)
        {
            Category = category;
            Level = level;
            Suppressed = suppressed;
            Text = text;
        }

        /// <summary>The category of the suppressed entries.</summary>
        public string Category { get; }

        /// <summary>The level of the suppressed entries (persist the summary itself as a Warning).</summary>
        public MessageType Level { get; }

        /// <summary>How many entries were suppressed.</summary>
        public int Suppressed { get; }

        /// <summary>Human-readable summary with the template and a few sample texts.</summary>
        public string Text { get; }
    }

    /// <summary>
    /// Shared log throttle so every path into a log store behaves the same. Per window: at most
    /// <see cref="MaxIdenticalPerWindow"/> rows with the same rendered text (category + level), and per (category, level,
    /// template) at most <see cref="MaxErrorsPerTemplatePerWindow"/> Errors or <see cref="MaxWarningsPerTemplatePerWindow"/>
    /// of any other level. Critical is never throttled. Every key that suppressed anything yields ONE
    /// <see cref="LogStoreThrottleSummary"/> when its window ends (or when forced), collected with <see cref="TakeSummaries"/>.
    /// Thread safe.
    /// </summary>
    public sealed class LogStoreThrottle
    {

        /// <summary>Most Error rows one (category, template) may persist per window.</summary>
        public const int MaxErrorsPerTemplatePerWindow = 200;
        /// <summary>Most rows with the same rendered text (category + level) per window.</summary>
        public const int MaxIdenticalPerWindow = 5;

        /// <summary>Distinct keys kept before every pending count is summarized and the table is reset (bounds memory).</summary>
        public const int MaxKeys = 5000;

        /// <summary>Sample texts kept per suppressing key for its summary.</summary>
        public const int MaxSamplesPerKey = 5;

        /// <summary>Most non-Error rows one (category, level, template) may persist per window.</summary>
        public const int MaxWarningsPerTemplatePerWindow = 50;

        /// <summary>Default window length.</summary>
        public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);
        private readonly TimeSpan _window;
        private readonly ConcurrentQueue<LogStoreThrottleSummary> _ready = new ConcurrentQueue<LogStoreThrottleSummary>();
        private readonly object _resetSync = new object();

        private readonly ConcurrentDictionary<string, State> _states = new ConcurrentDictionary<string, State>(StringComparer.Ordinal);
        private readonly Func<DateTime> _utcNow;

        /// <summary>
        /// Creates a throttle with the <see cref="DefaultWindow"/> and the system UTC clock.
        /// </summary>
        public LogStoreThrottle()
            : this(DefaultWindow, () => DateTime.UtcNow)
        {
        }

        /// <summary>
        /// Creates a throttle with an explicit window and clock (tests inject the clock).
        /// </summary>
        /// <param name="window">Window length; must be positive.</param>
        /// <param name="utcNow">The UTC clock.</param>
        public LogStoreThrottle(TimeSpan window, Func<DateTime> utcNow)
        {
            if (window <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(window), window, "The throttle window must be positive.");
            }
            _window = window;
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
        }

        /// <summary>
        /// Returns the summaries that are ready: windows that rolled over in <see cref="TryPass"/>, plus every key whose
        /// window has ended. With <paramref name="force"/>, every pending count is summarized now (call it at shutdown so
        /// a suppressed count is never lost).
        /// </summary>
        /// <param name="force">Summarize keys whose window is still open too.</param>
        /// <returns>The summaries, possibly empty.</returns>
        public IReadOnlyList<LogStoreThrottleSummary> TakeSummaries(bool force)
        {
            SummarizeAll(_utcNow(), force, retireAll: false);
            List<LogStoreThrottleSummary> taken = new List<LogStoreThrottleSummary>();
            while (_ready.TryDequeue(out LogStoreThrottleSummary? summary))
            {
                taken.Add(summary);
            }
            return taken;
        }

        /// <summary>
        /// Decides whether one entry may be persisted, counting it either way.
        /// </summary>
        /// <param name="category">The entry's category.</param>
        /// <param name="level">The entry's level; Critical always passes.</param>
        /// <param name="template">The message template (ILogger format) or null to use the rendered text.</param>
        /// <param name="rendered">The final message text.</param>
        /// <returns>True to persist, false when suppressed.</returns>
        public bool TryPass(string category, MessageType level, string? template, string rendered)
        {
            if (category == null)
            {
                throw new ArgumentNullException(nameof(category));
            }
            if (level == MessageType.Critical)
            {
                return true;
            }
            if (rendered == null)
            {
                throw new ArgumentNullException(nameof(rendered));
            }
            DateTime now = _utcNow();
            if (_states.Count > MaxKeys)
            {
                SummarizeAll(now, force: true, retireAll: true);
            }
            string identicalKey = "I|" + category + "|" + level + "|" + rendered;
            if (!Pass(identicalKey, category, rendered, level, rendered, MaxIdenticalPerWindow, now))
            {
                return false;
            }
            string shape = template == null ? rendered : template;
            string templateKey = "T|" + category + "|" + level + "|" + shape;
            int cap = level == MessageType.Error ? MaxErrorsPerTemplatePerWindow : MaxWarningsPerTemplatePerWindow;
            return Pass(templateKey, category, shape, level, rendered, cap, now);
        }

        /// <summary>Cuts text to a maximum length.</summary>
        /// <param name="text">The text.</param>
        /// <param name="max">The most characters to keep.</param>
        /// <returns>The text, truncated when longer.</returns>
        private static string Clip(string text, int max) => text.Length <= max ? text : text.Substring(0, max);

        /// <summary>Counts one entry against a key's window, replacing a state that is being retired.</summary>
        /// <param name="key">The throttle key.</param>
        /// <param name="category">The entry's category.</param>
        /// <param name="shape">The template or text named in the summary.</param>
        /// <param name="level">The entry's level.</param>
        /// <param name="rendered">The final message text.</param>
        /// <param name="cap">The most entries the key may pass per window.</param>
        /// <param name="now">The current UTC time.</param>
        /// <returns>True when the entry is within the cap.</returns>
        private bool Pass(string key, string category, string shape, MessageType level, string rendered, int cap, DateTime now)
        {
            while (true)
            {
                State state = _states.GetOrAdd(key, _ => new State(now, category, shape, level));
                lock (state)
                {
                    if (state.Retired)
                    {
                        // Being dropped by SummarizeAll: count this entry on the State that replaces it.
                        Thread.Yield();
                        continue;
                    }
                    return PassLocked(state, cap, rendered, now);
                }
            }
        }

        /// <summary>Rolls the window over if it ended, then counts the entry. The caller holds the state's lock.</summary>
        /// <param name="state">The counters of the key.</param>
        /// <param name="cap">The most entries per window.</param>
        /// <param name="rendered">The message text, sampled when suppressed.</param>
        /// <param name="now">The current UTC time.</param>
        /// <returns>True when the entry is within the cap.</returns>
        private bool PassLocked(State state, int cap, string rendered, DateTime now)
        {
            if (now - state.WindowStart >= _window)
            {
                if (state.Suppressed > 0)
                {
                    _ready.Enqueue(Summarize(state, now));
                }
                state.WindowStart = now;
                state.Count = 0;
                state.Suppressed = 0;
                state.Samples.Clear();
            }
            if (state.Count < cap)
            {
                state.Count++;
                return true;
            }
            state.Suppressed++;
            string sample = Clip(rendered, 300);
            if (state.Samples.Count < MaxSamplesPerKey && !state.Samples.Contains(sample))
            {
                state.Samples.Add(sample);
            }
            return false;
        }

        /// <summary>Removes retired states from the table without removing a fresh state added for the same key.</summary>
        /// <param name="finished">The keys whose states were retired.</param>
        private void RemoveRetired(List<string> finished)
        {
            foreach (string key in finished)
            {
                // Remove only the retired instance: a fresh State added for the key meanwhile stays.
                if (_states.TryGetValue(key, out State? current) && current.Retired)
                {
                    // ICollection.Remove(pair) removes only when the value is still this instance, atomically (TryRemove(pair) is .NET 5+ only).
                    ((ICollection<KeyValuePair<string, State>>)_states).Remove(new KeyValuePair<string, State>(key, current));
                }
            }
        }

        /// <summary>Builds the summary of a key's suppressed entries.</summary>
        /// <param name="state">The counters of the key.</param>
        /// <param name="now">The end of the reported period.</param>
        /// <returns>The summary with the template and samples.</returns>
        private static LogStoreThrottleSummary Summarize(State state, DateTime now)
        {
            StringBuilder text = new StringBuilder();
            text.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                "[{0} similar {1} entr(ies) suppressed by the log throttle between {2:u} and {3:u}] ",
                state.Suppressed, state.Level, state.WindowStart, now);
            text.Append(state.Category).Append(": '").Append(Clip(state.Template, 300)).Append('\'');
            if (state.Samples.Count > 0)
            {
                text.Append("; suppressed samples: ").Append(string.Join(" | ", state.Samples));
            }
            return new LogStoreThrottleSummary(state.Category, state.Level, state.Suppressed, text.ToString());
        }

        // A State leaves the table only after it is marked Retired inside its own lock, with its pending count already
        // summarized. Pass() re-fetches when it locks a retired State, so a concurrent entry is counted on the fresh State
        // and never on one that is being dropped.
        /// <summary>Queues summaries for keys whose window ended and retires those keys.</summary>
        /// <param name="now">The current UTC time.</param>
        /// <param name="force">True to also summarize keys whose window is still open.</param>
        /// <param name="retireAll">True to also drop the keys that were force summarized.</param>
        private void SummarizeAll(DateTime now, bool force, bool retireAll)
        {
            lock (_resetSync)
            {
                List<string> finished = new List<string>();
                foreach (KeyValuePair<string, State> pair in _states)
                {
                    State state = pair.Value;
                    lock (state)
                    {
                        if (state.Retired)
                        {
                            continue;
                        }
                        bool windowOver = now - state.WindowStart >= _window;
                        if (!windowOver && !force)
                        {
                            continue;
                        }
                        if (state.Suppressed > 0)
                        {
                            _ready.Enqueue(Summarize(state, now));
                        }
                        state.Suppressed = 0;
                        state.Samples.Clear();
                        if (windowOver || retireAll)
                        {
                            // Every pending count of this key was just summarized, so dropping it loses nothing.
                            state.Retired = true;
                            finished.Add(pair.Key);
                        }
                    }
                }
                RemoveRetired(finished);
            }
        }

        /// <summary>The counters of one throttle key, guarded by locking the instance.</summary>
        private sealed class State
        {
            internal readonly List<string> Samples = new List<string>();
            internal int Count;
            internal bool Retired;
            internal int Suppressed;

            internal DateTime WindowStart;
            /// <summary>Starts the first window of a key.</summary>
            /// <param name="windowStart">When the window starts.</param>
            /// <param name="category">The category of the key.</param>
            /// <param name="template">The template or text of the key.</param>
            /// <param name="level">The level of the key.</param>
            internal State(DateTime windowStart, string category, string template, MessageType level)
            {
                WindowStart = windowStart;
                Category = category;
                Template = template;
                Level = level;
            }
            /// <summary>The category of the key.</summary>
            internal string Category { get; }
            /// <summary>The level of the key.</summary>
            internal MessageType Level { get; }
            /// <summary>The template or text of the key.</summary>
            internal string Template { get; }
        }
    }
}

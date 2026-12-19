// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// One summary produced by <see cref="LogStoreThrottle"/> for a key that suppressed entries.
    /// </summary>
    public sealed class LogStoreThrottleSummary
    {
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
        /// <summary>Most rows with the same rendered text (category + level) per window.</summary>
        public const int MaxIdenticalPerWindow = 5;

        /// <summary>Most non-Error rows one (category, level, template) may persist per window.</summary>
        public const int MaxWarningsPerTemplatePerWindow = 50;

        /// <summary>Most Error rows one (category, template) may persist per window.</summary>
        public const int MaxErrorsPerTemplatePerWindow = 200;

        /// <summary>Distinct keys kept before every pending count is summarized and the table is reset (bounds memory).</summary>
        public const int MaxKeys = 5000;

        /// <summary>Sample texts kept per suppressing key for its summary.</summary>
        public const int MaxSamplesPerKey = 5;

        /// <summary>Default window length.</summary>
        public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

        private readonly ConcurrentDictionary<string, State> _states = new ConcurrentDictionary<string, State>(StringComparer.Ordinal);
        private readonly ConcurrentQueue<LogStoreThrottleSummary> _ready = new ConcurrentQueue<LogStoreThrottleSummary>();
        private readonly Func<DateTime> _utcNow;
        private readonly TimeSpan _window;
        private readonly object _resetSync = new object();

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

        // A State leaves the table only after it is marked Retired inside its own lock, with its pending count already
        // summarized. Pass() re-fetches when it locks a retired State, so a concurrent entry is counted on the fresh State
        // and never on one that is being dropped.
        private void SummarizeAll(DateTime now, bool force, bool retireAll)
        {
            lock (_resetSync)
            {
                List<string> finished = new List<string>();
                foreach (KeyValuePair<string, State> pair in _states)
                {
                    SummarizeState(pair.Key, pair.Value, now, force, retireAll, finished);
                }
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
        }

        /// <summary>
        /// Summarizes and, when its window ended or all keys retire, retires one state. Called under
        /// <see cref="_resetSync"/>.
        /// </summary>
        /// <param name="key">The key the state is stored under.</param>
        /// <param name="state">The state to summarize.</param>
        /// <param name="now">The current UTC time.</param>
        /// <param name="force">Summarize keys whose window is still open too.</param>
        /// <param name="retireAll">Retire every key, not only those whose window ended.</param>
        /// <param name="finished">Collects the keys whose states were retired.</param>
        private void SummarizeState(string key, State state, DateTime now, bool force, bool retireAll, List<string> finished)
        {
            lock (state)
            {
                if (state.Retired)
                {
                    return;
                }
                bool windowOver = now - state.WindowStart >= _window;
                if (!windowOver && !force)
                {
                    return;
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
                    finished.Add(key);
                }
            }
        }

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

        private static LogStoreThrottleSummary Summarize(State state, DateTime now)
        {
            StringBuilder text = new StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture,
                "[{0} similar {1} entr(ies) suppressed by the log throttle between {2:u} and {3:u}] ",
                state.Suppressed,
                state.Level,
                state.WindowStart,
                now));
            text.Append(state.Category).Append(": '").Append(Clip(state.Template, 300)).Append('\'');
            if (state.Samples.Count > 0)
            {
                text.Append("; suppressed samples: ").Append(string.Join(" | ", state.Samples));
            }
            return new LogStoreThrottleSummary(state.Category, state.Level, state.Suppressed, text.ToString());
        }

        private static string Clip(string text, int max) => text.Length <= max ? text : text.Substring(0, max);

        private sealed class State
        {
            internal readonly List<string> Samples = new List<string>();
            internal int Count;
            internal bool Retired;
            internal int Suppressed;

            internal DateTime WindowStart;
            internal State(DateTime windowStart, string category, string template, MessageType level)
            {
                WindowStart = windowStart;
                Category = category;
                Template = template;
                Level = level;
            }
            internal string Category { get; }
            internal MessageType Level { get; }
            internal string Template { get; }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Logging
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
}

// Jesus is King ✝️
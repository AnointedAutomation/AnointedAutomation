// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Audit
{
    /// <summary>
    /// Sends each audit entry to every sink, in order, so one redaction can go to a JSON Lines file and to the
    /// application log at the same time. It holds no entries of its own: a store is the sink's job.
    /// </summary>
    public sealed class RedactionAuditLog
    {
        private readonly List<IRedactionAuditSink> _sinks;

        /// <summary>Creates a log.</summary>
        /// <param name="sinks">The sinks that receive every entry, in order. Not null; may be empty; no entry may be null.</param>
        /// <exception cref="ArgumentException">The sinks are null or hold a null entry.</exception>
        public RedactionAuditLog(IReadOnlyList<IRedactionAuditSink> sinks)
        {
            if (sinks == null)
            {
                throw new ArgumentException("An audit log needs its sinks; use an empty one for none.", nameof(sinks));
            }

            List<IRedactionAuditSink> copy = new List<IRedactionAuditSink>(sinks.Count);
            for (int i = 0; i < sinks.Count; i++)
            {
                if (sinks[i] == null)
                {
                    throw new ArgumentException("An audit sink entry is null.", nameof(sinks));
                }

                copy.Add(sinks[i]);
            }

            _sinks = copy;
        }

        /// <summary>Writes one entry to every sink, in order.</summary>
        /// <param name="entry">The entry to write. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is null.</exception>
        public void Write(RedactionAuditEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            for (int i = 0; i < _sinks.Count; i++)
            {
                _sinks[i].Write(entry);
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// One TXT resource record: the character-strings a DNS answer carries and their concatenation. A long SPF, DKIM or
    /// DMARC record is split into several character-strings over the wire, and RFC 7208, RFC 6376 and RFC 7489 all read
    /// the record as the concatenation, so a check needs both views.
    /// </summary>
    public sealed class DnsTxtRecord
    {
        private readonly IReadOnlyList<string> _segments;

        /// <summary>Creates a TXT record.</summary>
        /// <param name="segments">The character-strings of the record, in order. The list is copied.</param>
        /// <exception cref="ArgumentNullException"><paramref name="segments"/> is null.</exception>
        /// <exception cref="ArgumentException">A segment is null.</exception>
        public DnsTxtRecord(IReadOnlyList<string> segments)
        {
            if (segments == null)
            {
                throw new ArgumentNullException(nameof(segments));
            }

            List<string> copy = new List<string>(segments.Count);
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i] == null)
                {
                    throw new ArgumentException("A TXT record segment must not be null.", nameof(segments));
                }
                copy.Add(segments[i]);
            }

            _segments = copy.AsReadOnly();
            Text = string.Concat(copy);
        }

        /// <summary>The character-strings of the record, in order.</summary>
        public IReadOnlyList<string> Segments { get { return _segments; } }

        /// <summary>The record text, the segments concatenated in order.</summary>
        public string Text { get; }
    }
}

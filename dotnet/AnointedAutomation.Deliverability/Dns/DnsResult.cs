// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// The outcome of one DNS query. <see cref="None"/> is the undetermined value (the enum convention for value 0) and
    /// a resolver never returns it; the other values are ordinary DNS outcomes, so a check reads them instead of
    /// catching exceptions.
    /// </summary>
    public enum DnsStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The name exists and has at least one record of the requested type.</summary>
        Ok = 1,

        /// <summary>The name does not exist (NXDOMAIN, RFC 1035 section 4.1.1).</summary>
        NxDomain = 2,

        /// <summary>The name exists but has no record of the requested type (NODATA).</summary>
        NoData = 3,

        /// <summary>The query timed out before an answer arrived.</summary>
        Timeout = 4,

        /// <summary>The server answered with a failure (SERVFAIL).</summary>
        ServerFail = 5
    }

    /// <summary>
    /// One DNS answer: the status and the records the answer carries as text. An <see cref="DnsStatus.Ok"/> answer has
    /// at least one record; every other status carries none, so a failed lookup can never be mistaken for an empty
    /// answer. TXT records are the joined character-strings of one record and MX records are
    /// <c>"&lt;preference&gt; &lt;host&gt;"</c>.
    /// </summary>
    public sealed class DnsResult
    {
        private readonly IReadOnlyList<string> _records;

        /// <summary>Creates a DNS answer.</summary>
        /// <param name="status">The outcome. <see cref="DnsStatus.None"/> is rejected.</param>
        /// <param name="records">The records as text. Required for <see cref="DnsStatus.Ok"/>, empty otherwise.</param>
        /// <exception cref="ArgumentException">
        /// The status is None, an Ok answer has no records, a non-Ok answer carries records, or a record is null.
        /// </exception>
        /// <exception cref="ArgumentNullException"><paramref name="records"/> is null.</exception>
        public DnsResult(DnsStatus status, IReadOnlyList<string> records)
        {
            if (status == DnsStatus.None)
            {
                throw new ArgumentException("A DNS result needs a status.", nameof(status));
            }
            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }
            if (status == DnsStatus.Ok && records.Count == 0)
            {
                throw new ArgumentException("An Ok DNS result needs at least one record.", nameof(records));
            }
            if (status != DnsStatus.Ok && records.Count > 0)
            {
                throw new ArgumentException("Only an Ok DNS result carries records.", nameof(records));
            }

            List<string> copy = new List<string>(records.Count);
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i] == null)
                {
                    throw new ArgumentException("A DNS record must not be null.", nameof(records));
                }
                copy.Add(records[i]);
            }

            Status = status;
            _records = copy.AsReadOnly();
        }

        /// <summary>The records the answer carries as text, empty unless the status is Ok.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Records { get { return _records; } }

        /// <summary>The outcome of the query.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public DnsStatus Status { get; }
    }
}

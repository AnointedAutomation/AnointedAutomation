// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// The one abstraction every network read goes through, so a check never talks to DNS itself and every test can
    /// answer from a table without touching the network. An ordinary DNS outcome (the name does not exist, it has no
    /// record of the type, the query timed out, the server failed) is a <see cref="DnsStatus"/> on the returned
    /// <see cref="DnsResult"/>, never an exception; only a programming error or a cancelled query throws.
    /// </summary>
    public interface IDnsResolver
    {
        /// <summary>Reads the TXT records at a name.</summary>
        /// <param name="name">The absolute DNS name, for example <c>example.com</c> or <c>_dmarc.example.com</c>.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per TXT record, its character-strings joined.</returns>
        Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default);

        /// <summary>Reads the A records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per IPv4 address, in dotted-quad text.</returns>
        Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default);

        /// <summary>Reads the AAAA records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per IPv6 address, in RFC 5952 text.</returns>
        Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default);

        /// <summary>Reads the MX records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per MX record, as <c>"&lt;preference&gt; &lt;host&gt;"</c>, lowest preference first.</returns>
        Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default);

        /// <summary>Reads the PTR records for an address.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per PTR name.</returns>
        Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default);

        /// <summary>Reads the CNAME record at a name, which DKIM selector resolution (#839) follows.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The single target name when the name is an alias.</returns>
        Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default);
    }
}

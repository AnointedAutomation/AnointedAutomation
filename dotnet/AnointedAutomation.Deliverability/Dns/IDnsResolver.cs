// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// The one abstraction every network read goes through, so a check never talks to DNS itself and every test can use
    /// a fake resolver without touching the network. Implementations apply their own timeout and answer-size limits
    /// and fail with a <see cref="DnsResolutionException"/> rather than returning a made-up answer.
    /// </summary>
    public interface IDnsResolver
    {
        /// <summary>Reads the TXT records at a name.</summary>
        /// <param name="name">The absolute DNS name, for example <c>example.com</c> or <c>_dmarc.example.com</c>.</param>
        /// <param name="cancellationToken">Cancels the lookup.</param>
        /// <returns>The TXT records at the name, in the order the resolver returned them.</returns>
        /// <exception cref="DnsResolutionException">The lookup failed.</exception>
        Task<IReadOnlyList<DnsTxtRecord>> ResolveTxtAsync(string name, CancellationToken cancellationToken = default);

        /// <summary>Reads the A and AAAA addresses at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="cancellationToken">Cancels the lookup.</param>
        /// <returns>The addresses at the name.</returns>
        /// <exception cref="DnsResolutionException">The lookup failed.</exception>
        Task<IReadOnlyList<IPAddress>> ResolveAddressesAsync(string name, CancellationToken cancellationToken = default);

        /// <summary>Reads the MX records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="cancellationToken">Cancels the lookup.</param>
        /// <returns>The MX records at the name.</returns>
        /// <exception cref="DnsResolutionException">The lookup failed.</exception>
        Task<IReadOnlyList<DnsMxRecord>> ResolveMxAsync(string name, CancellationToken cancellationToken = default);

        /// <summary>Reads the PTR names for an address.</summary>
        /// <param name="address">The address to reverse.</param>
        /// <param name="cancellationToken">Cancels the lookup.</param>
        /// <returns>The PTR names for the address.</returns>
        /// <exception cref="DnsResolutionException">The lookup failed.</exception>
        Task<IReadOnlyList<string>> ResolvePtrAsync(IPAddress address, CancellationToken cancellationToken = default);
    }
}

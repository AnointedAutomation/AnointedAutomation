// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #836: every network read goes through <see cref="IDnsResolver"/>, so a test can answer from a table and
    /// never touch DNS.
    /// </summary>
    public class FakeDnsResolverTests
    {
        /// <summary>
        /// Proves a hand-written resolver satisfies the abstraction and returns exactly the TXT, address, MX and PTR
        /// answers the test supplied.
        /// </summary>
        [Fact]
        public async Task FakeResolver_AnswersFromItsTables()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Txt["example.com"] = new List<DnsTxtRecord> { new DnsTxtRecord(new List<string> { "v=spf1 -all" }) };
            resolver.Addresses["example.com"] = new List<IPAddress> { IPAddress.Parse("192.0.2.10") };
            resolver.Mx["example.com"] = new List<DnsMxRecord> { new DnsMxRecord(10, "mail.example.com") };
            resolver.Ptr[IPAddress.Parse("192.0.2.10")] = new List<string> { "mail.example.com" };

            IReadOnlyList<DnsTxtRecord> txt = await resolver.ResolveTxtAsync("example.com");
            IReadOnlyList<IPAddress> addresses = await resolver.ResolveAddressesAsync("example.com");
            IReadOnlyList<DnsMxRecord> mx = await resolver.ResolveMxAsync("example.com");
            IReadOnlyList<string> ptr = await resolver.ResolvePtrAsync(IPAddress.Parse("192.0.2.10"));

            Assert.Equal("v=spf1 -all", Assert.Single(txt).Text);
            Assert.Equal(IPAddress.Parse("192.0.2.10"), Assert.Single(addresses));
            Assert.Equal("mail.example.com", Assert.Single(mx).Exchange);
            Assert.Equal("mail.example.com", Assert.Single(ptr));
        }

        /// <summary>Proves an unknown name is reported as a resolution failure rather than an empty answer.</summary>
        [Fact]
        public async Task FakeResolver_UnknownName_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DnsResolutionException error = await Assert.ThrowsAsync<DnsResolutionException>(
                () => resolver.ResolveTxtAsync("missing.example.com"));

            Assert.Equal("No TXT answer for missing.example.com.", error.Message);
        }

        private sealed class FakeDnsResolver : IDnsResolver
        {
            internal Dictionary<string, IReadOnlyList<DnsTxtRecord>> Txt { get; } = new Dictionary<string, IReadOnlyList<DnsTxtRecord>>();

            internal Dictionary<string, IReadOnlyList<IPAddress>> Addresses { get; } = new Dictionary<string, IReadOnlyList<IPAddress>>();

            internal Dictionary<string, IReadOnlyList<DnsMxRecord>> Mx { get; } = new Dictionary<string, IReadOnlyList<DnsMxRecord>>();

            internal Dictionary<IPAddress, IReadOnlyList<string>> Ptr { get; } = new Dictionary<IPAddress, IReadOnlyList<string>>();

            public Task<IReadOnlyList<DnsTxtRecord>> ResolveTxtAsync(string name, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<DnsTxtRecord>? answer;
                if (!Txt.TryGetValue(name, out answer) || answer == null)
                {
                    throw new DnsResolutionException("No TXT answer for " + name + ".");
                }
                return Task.FromResult(answer);
            }

            public Task<IReadOnlyList<IPAddress>> ResolveAddressesAsync(string name, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<IPAddress>? answer;
                if (!Addresses.TryGetValue(name, out answer) || answer == null)
                {
                    throw new DnsResolutionException("No address answer for " + name + ".");
                }
                return Task.FromResult(answer);
            }

            public Task<IReadOnlyList<DnsMxRecord>> ResolveMxAsync(string name, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<DnsMxRecord>? answer;
                if (!Mx.TryGetValue(name, out answer) || answer == null)
                {
                    throw new DnsResolutionException("No MX answer for " + name + ".");
                }
                return Task.FromResult(answer);
            }

            public Task<IReadOnlyList<string>> ResolvePtrAsync(IPAddress address, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<string>? answer;
                if (!Ptr.TryGetValue(address, out answer) || answer == null)
                {
                    throw new DnsResolutionException("No PTR answer for " + address + ".");
                }
                return Task.FromResult(answer);
            }
        }
    }
}

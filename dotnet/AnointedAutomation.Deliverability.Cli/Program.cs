// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Cli
{
    /// <summary>The entry point of the <c>anointed-deliverability</c> dotnet tool.</summary>
    public static class Program
    {
        /// <summary>The retry count and concurrency the tool shares with <see cref="DnsResolverOptions.Recommended"/>.</summary>
        private const int Retries = 1;

        private const int MaxConcurrency = 8;

        /// <summary>Runs the tool over the console and the production resolver.</summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>The process exit code: 0 passed, 1 failed, 2 invalid arguments.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> is null.</exception>
        public static async Task<int> Main(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            CliRunResult result = await DeliverabilityCli
                .RunAsync(args, Console.In, Console.Out, Console.Error, CreateResolver, CancellationToken.None)
                .ConfigureAwait(false);
            return result.ExitCode;
        }

        /// <summary>
        /// Builds the production resolver from the parsed <c>--nameserver</c> and <c>--timeout</c> values. No server is
        /// baked in: without the flag the resolver asks the servers the operating system reports, and a machine with
        /// none raises an error the caller answers by passing the flag.
        /// </summary>
        /// <param name="options">The parsed command line.</param>
        /// <returns>The resolver.</returns>
        /// <exception cref="ArgumentException">A <c>--nameserver</c> value is not an IP address.</exception>
        /// <exception cref="InvalidOperationException">The system reports no DNS server.</exception>
        private static IDnsResolver CreateResolver(DeliverabilityCliOptions options)
        {
            IReadOnlyList<IPAddress> nameservers;
            if (options.Nameservers.Count == 0)
            {
                nameservers = DnsResolverOptions.FromSystem();
            }
            else
            {
                List<IPAddress> parsed = new List<IPAddress>(options.Nameservers.Count);
                for (int i = 0; i < options.Nameservers.Count; i++)
                {
                    IPAddress? address;
                    if (!IPAddress.TryParse(options.Nameservers[i], out address) || address == null)
                    {
                        throw new ArgumentException("--nameserver needs an IP address: " + options.Nameservers[i] + " is not one.");
                    }
                    parsed.Add(address);
                }
                nameservers = parsed.AsReadOnly();
            }

            DnsResolverOptions resolverOptions = options.TimeoutMs == null
                ? DnsResolverOptions.Recommended(nameservers)
                : new DnsResolverOptions(
                    nameservers,
                    TimeSpan.FromMilliseconds(options.TimeoutMs.Value),
                    Retries,
                    MaxConcurrency);
            return new UdpTcpDnsResolver(resolverOptions);
        }
    }
}

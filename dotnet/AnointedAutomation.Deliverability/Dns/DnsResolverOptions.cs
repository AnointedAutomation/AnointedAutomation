// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// Everything the default DNS resolver needs: the name servers to ask, how long one query may take, how many times
    /// to retry and how many queries may run at once. Every value is required, because the library hides no default.
    /// <see cref="Recommended"/> offers the values an audit usually wants, so a caller still chooses them explicitly.
    /// </summary>
    public sealed class DnsResolverOptions
    {
        private const int MaxConcurrencyLimit = 64;
        private const int MaxRetries = 3;
        private const int MaxTimeoutMilliseconds = 60000;
        private const int MinTimeoutMilliseconds = 100;

        private readonly IReadOnlyList<IPAddress> _nameservers;

        /// <summary>Creates the options.</summary>
        /// <param name="nameservers">The name servers to ask, in order. At least one, no null entries.</param>
        /// <param name="queryTimeout">How long one query may take, from 100 ms to 60 s.</param>
        /// <param name="retries">How many times to retry, from 0 to 3.</param>
        /// <param name="maxConcurrency">How many queries may run at once, from 1 to 64.</param>
        /// <exception cref="ArgumentNullException"><paramref name="nameservers"/> is null.</exception>
        /// <exception cref="ArgumentException">The list is empty or holds a null address.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
        public DnsResolverOptions(IReadOnlyList<IPAddress> nameservers, TimeSpan queryTimeout, int retries, int maxConcurrency)
        {
            _nameservers = CopyNameservers(nameservers);

            int milliseconds = (int)queryTimeout.TotalMilliseconds;
            if (milliseconds < MinTimeoutMilliseconds || milliseconds > MaxTimeoutMilliseconds)
            {
                throw new ArgumentOutOfRangeException(nameof(queryTimeout), "The query timeout must be from 100 ms to 60 s.");
            }
            if (retries < 0 || retries > MaxRetries)
            {
                throw new ArgumentOutOfRangeException(nameof(retries), "The retry count must be from 0 to 3.");
            }
            if (maxConcurrency < 1 || maxConcurrency > MaxConcurrencyLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(maxConcurrency), "The concurrency limit must be from 1 to 64.");
            }

            QueryTimeout = queryTimeout;
            Retries = retries;
            MaxConcurrency = maxConcurrency;
        }

        /// <summary>How many queries may run at once.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int MaxConcurrency { get; }

        /// <summary>The name servers to ask, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<IPAddress> Nameservers { get { return _nameservers; } }

        /// <summary>How long one query may take.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TimeSpan QueryTimeout { get; }

        /// <summary>How many times a query is retried over the name servers before the resolver gives up.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int Retries { get; }

        /// <summary>
        /// The DNS servers the operating system reports, in interface order without duplicates. There is no baked-in
        /// public server, so a machine with none is an error the caller must answer by passing name servers itself.
        /// </summary>
        /// <returns>The system name servers.</returns>
        /// <exception cref="InvalidOperationException">The system reports no DNS server.</exception>
        public static IReadOnlyList<IPAddress> FromSystem()
        {
            List<IPAddress> addresses = new List<IPAddress>();
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                NetworkInterface networkInterface = interfaces[i];
                if (networkInterface.OperationalStatus != OperationalStatus.Up)
                {
                    continue;
                }

                IPInterfaceProperties properties = networkInterface.GetIPProperties();
                foreach (IPAddress address in properties.DnsAddresses.Where(address => !addresses.Contains(address)))
                {
                    addresses.Add(address);
                }
            }

            if (addresses.Count == 0)
            {
                throw new InvalidOperationException("No system DNS servers found; pass Nameservers explicitly.");
            }

            return addresses.AsReadOnly();
        }

        /// <summary>
        /// The values an audit usually wants, so the caller still passes them explicitly: a 5 second timeout, one
        /// retry and 8 concurrent queries.
        /// </summary>
        /// <param name="nameservers">The name servers to ask, in order.</param>
        /// <returns>The recommended options.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="nameservers"/> is null.</exception>
        /// <exception cref="ArgumentException">The list is empty or holds a null address.</exception>
        public static DnsResolverOptions Recommended(IReadOnlyList<IPAddress> nameservers)
        {
            return new DnsResolverOptions(nameservers, TimeSpan.FromSeconds(5), 1, 8);
        }

        private static IReadOnlyList<IPAddress> CopyNameservers(IReadOnlyList<IPAddress> nameservers)
        {
            if (nameservers == null)
            {
                throw new ArgumentNullException(nameof(nameservers));
            }
            if (nameservers.Count == 0)
            {
                throw new ArgumentException("At least one name server is required.", nameof(nameservers));
            }

            List<IPAddress> copy = new List<IPAddress>(nameservers.Count);
            for (int i = 0; i < nameservers.Count; i++)
            {
                IPAddress? address = nameservers[i];
                if (address == null)
                {
                    throw new ArgumentException("A name server must not be null.", nameof(nameservers));
                }
                copy.Add(address);
            }
            return copy.AsReadOnly();
        }
    }
}

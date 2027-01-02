// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Ptr
{
    /// <summary>
    /// What <see cref="PtrChecker"/> found for one sending address: the first PTR name it read, if any, and whether a
    /// forward lookup of any PTR name returns the address again. Every property is a read-only value.
    /// </summary>
    public sealed class PtrIpResult
    {
        /// <summary>Creates an address result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="ip">The address as text.</param>
        /// <param name="ptrName">The first PTR name of the address, or null when it has none.</param>
        /// <param name="forwardConfirmed">True when an A or AAAA record of one PTR name is the address itself.</param>
        /// <exception cref="ArgumentNullException"><paramref name="ip"/> is null.</exception>
        internal PtrIpResult(string ip, string? ptrName, bool forwardConfirmed)
        {
            if (ip == null)
            {
                throw new ArgumentNullException(nameof(ip));
            }

            Ip = ip;
            PtrName = ptrName;
            ForwardConfirmed = forwardConfirmed;
        }

        /// <summary>True when an A or AAAA record of one PTR name is the address itself (forward-confirmed reverse DNS).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool ForwardConfirmed { get; }

        /// <summary>The sending address, as text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Ip { get; }

        /// <summary>The first PTR name of the address, or null when it has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? PtrName { get; }
    }
}

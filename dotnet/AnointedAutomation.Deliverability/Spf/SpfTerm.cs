// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace AnointedAutomation.Deliverability.Spf
{
    /// <summary>
    /// One directive or modifier of an SPF record, parsed from one space-separated token (RFC 7208 section 12). The
    /// name is lower case whatever the record says, so callers compare it with <c>string.Equals</c> and never re-case
    /// it.
    /// </summary>
    internal sealed class SpfTerm
    {
        /// <summary>Creates a term.</summary>
        /// <param name="qualifier">The qualifier: <c>+</c>, <c>-</c>, <c>~</c> or <c>?</c>.</param>
        /// <param name="name">The lower-case mechanism or modifier name.</param>
        /// <param name="domain">The domain the term names, or null when it uses the record's own domain.</param>
        /// <param name="address">The network an <c>ip4</c> or <c>ip6</c> term names, or null.</param>
        /// <param name="prefixLength">The network prefix length for an <c>ip4</c> or <c>ip6</c> term.</param>
        /// <param name="hasMacro">True when the term uses a macro, so it is not followed.</param>
        /// <param name="raw">The token exactly as the record wrote it, for evidence.</param>
        internal SpfTerm(char qualifier, string name, string? domain, IPAddress? address, int prefixLength, bool hasMacro, string raw)
        {
            Qualifier = qualifier;
            Name = name;
            Domain = domain;
            Address = address;
            PrefixLength = prefixLength;
            HasMacro = hasMacro;
            Raw = raw;
        }

        /// <summary>The network an <c>ip4</c> or <c>ip6</c> term names, or null.</summary>
        internal IPAddress? Address { get; }

        /// <summary>The domain the term names, or null when it uses the record's own domain.</summary>
        internal string? Domain { get; }

        /// <summary>True when the term uses a macro, so it is not followed.</summary>
        internal bool HasMacro { get; }

        /// <summary>The lower-case mechanism or modifier name.</summary>
        internal string Name { get; }

        /// <summary>The network prefix length for an <c>ip4</c> or <c>ip6</c> term.</summary>
        internal int PrefixLength { get; }

        /// <summary>The qualifier: <c>+</c>, <c>-</c>, <c>~</c> or <c>?</c>.</summary>
        internal char Qualifier { get; }

        /// <summary>The token exactly as the record wrote it, for evidence.</summary>
        internal string Raw { get; }
    }
}

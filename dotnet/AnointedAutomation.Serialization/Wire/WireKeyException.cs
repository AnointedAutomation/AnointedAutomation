// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// One key the profile cannot reproduce by rule: the vendor's exact key at one place of one blob, recorded so the
    /// outbound walk restores it byte for byte.
    /// </summary>
    [JsonConverter(typeof(WireKeyExceptionConverter))]
    public sealed class WireKeyException : Exception
    {
        /// <summary>Creates an exception record.</summary>
        /// <param name="pointer">RFC 6901 JSON Pointer of the key in the Anointed tree (our keys, array indices as decimals).</param>
        /// <param name="vendorKey">The vendor's exact key.</param>
        public WireKeyException(string pointer, string vendorKey)
            : base(pointer + " -> " + vendorKey)
        {
            ArgumentNullException.ThrowIfNull(pointer);
            ArgumentNullException.ThrowIfNull(vendorKey);
            Pointer = pointer;
            VendorKey = vendorKey;
        }

        /// <summary>RFC 6901 JSON Pointer of the key in the Anointed tree.</summary>
        public string Pointer { get; }

        /// <summary>The vendor's exact key.</summary>
        public string VendorKey { get; }
    }
}

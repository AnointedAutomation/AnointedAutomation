// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// The wire pattern of one stored blob: the profile it came through and every key that profile does not reverse by
    /// rule. Stored beside the blob (serialized with JsonCasingConvention as
    /// <c>{"Profile":"VendorA","Exceptions":[{"Pointer":"/LineItems/0/Sku","VendorKey":"SKU"}]}</c>) so the vendor's exact keys
    /// can be restored later. <see cref="Exceptions"/> is an empty list, never null, when there are none.
    /// </summary>
    public sealed class WireStamp
    {
        /// <summary>Creates a stamp.</summary>
        /// <param name="profile">The <see cref="WireProfile.Name"/> the blob came through.</param>
        /// <param name="exceptions">The recorded exceptions; an empty list when there are none.</param>
        public WireStamp(string profile, IReadOnlyList<WireKeyException> exceptions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(profile);
            ArgumentNullException.ThrowIfNull(exceptions);
            Profile = profile;
            Exceptions = exceptions;
        }

        /// <summary>Every key the profile does not reverse by rule; empty when none.</summary>
        [JsonPropertyOrder(1)]
        public IReadOnlyList<WireKeyException> Exceptions { get; }

        /// <summary>The <see cref="WireProfile.Name"/> the blob came through.</summary>
        [JsonPropertyOrder(0)]
        public string Profile { get; }

        /// <summary>A stamp with no exceptions for <paramref name="profile"/>.</summary>
        public static WireStamp Empty(WireProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);
            return new WireStamp(profile.Name, new List<WireKeyException>());
        }
    }
}

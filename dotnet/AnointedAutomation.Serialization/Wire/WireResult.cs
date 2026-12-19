// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json.Nodes;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>The result of <see cref="WireBoundary.Inbound(WireProfile, System.ReadOnlySpan{byte})"/>: the Anointed-cased tree and its stamp.</summary>
    public sealed class WireResult
    {
        internal WireResult(JsonNode data, WireStamp stamp)
        {
            Data = data;
            Stamp = stamp;
        }

        /// <summary>The vendor JSON with every key rewritten to Anointed casing (key order preserved).</summary>
        public JsonNode Data { get; }

        /// <summary>The wire pattern needed to restore the vendor's exact keys.</summary>
        public WireStamp Stamp { get; }
    }
}

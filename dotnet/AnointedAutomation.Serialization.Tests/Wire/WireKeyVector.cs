// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AnointedAutomation.Serialization.Wire;
using Xunit;

namespace AnointedAutomation.Serialization.Tests.Wire
{
    /// <summary>One row of the shared key vector file.</summary>
    public sealed class WireKeyVector
    {
        /// <summary>Creates a row.</summary>
        public WireKeyVector(string vendorKey, WireValueKind kind, WireStyle style, string ours, string vendorBack)
        {
            VendorKey = vendorKey;
            Kind = kind;
            Style = style;
            Ours = ours;
            VendorBack = vendorBack;
        }

        /// <summary>The value kind.</summary>
        public WireValueKind Kind { get; }

        /// <summary>Expected Anointed key.</summary>
        public string Ours { get; }

        /// <summary>The style used to render back.</summary>
        public WireStyle Style { get; }

        /// <summary>Expected key rendered back in <see cref="Style"/>.</summary>
        public string VendorBack { get; }

        /// <summary>The vendor key.</summary>
        public string VendorKey { get; }
    }
}

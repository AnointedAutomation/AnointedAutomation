// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>Source-language terms and catalog notes for one virtue.</summary>
    public readonly record struct VirtueTerms
    {
        /// <summary>Gets the Greek term.</summary>
        public required string Greek { get; init; }

        /// <summary>Gets the Hebrew term.</summary>
        public required string Hebrew { get; init; }

        /// <summary>Gets the catalog note.</summary>
        public required string Note { get; init; }
    }
}

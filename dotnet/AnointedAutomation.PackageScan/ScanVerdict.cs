// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>How much attention a scanned package deserves.</summary>
    public enum ScanVerdict
    {
        /// <summary>The verdict was not determined.</summary>
        Unknown = 0,

        /// <summary>No findings, no rule errors and nothing unscanned. The report says "no suspicious patterns found", never "safe".</summary>
        Clean = 1,

        /// <summary>Capabilities only: the package can send data out or start a process, which many packages legitimately do.</summary>
        Informational = 2,

        /// <summary>Something needs a human: a threat without a network or process capability in the same file, install or build time code, or a rule that failed.</summary>
        Review = 3,

        /// <summary>A threat sits in the same file as a network or process capability, or as a network endpoint.</summary>
        High = 4,

        /// <summary>The package could not be read in full, so nothing about it is claimed.</summary>
        Unscanned = 5,
    }
}

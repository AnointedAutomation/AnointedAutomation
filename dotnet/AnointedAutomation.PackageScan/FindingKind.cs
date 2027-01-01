// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>What a <see cref="ScanFinding"/> reports about the code it was found in.</summary>
    public enum FindingKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,

        /// <summary>A capability the package has, such as a network call or a process launch. Normal on its own.</summary>
        Capability = 1,

        /// <summary>Something that looks like it sends data out or hides what it does, such as reading environment variables.</summary>
        Threat = 2,
    }
}

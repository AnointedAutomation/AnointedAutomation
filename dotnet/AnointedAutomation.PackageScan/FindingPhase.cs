// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>When the code a <see cref="ScanFinding"/> was found in runs.</summary>
    public enum FindingPhase
    {
        /// <summary>The phase was not determined. It is never treated as install or build time.</summary>
        Unknown = 0,

        /// <summary>The code runs when the package runs in an application.</summary>
        Runtime = 1,

        /// <summary>The code runs while the package manager installs dependencies, for example an install script.</summary>
        InstallTime = 2,

        /// <summary>The code runs while a project builds, for example an MSBuild target.</summary>
        BuildTime = 3,
    }
}

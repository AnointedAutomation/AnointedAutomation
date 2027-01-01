// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>How a <see cref="ScannedPackage"/> relates to the project that depends on it.</summary>
    public enum DependencyKind
    {
        /// <summary>The source does not declare the relationship, for example a single archive file with no dependency graph.</summary>
        Unknown = 0,

        /// <summary>The project declares the package as a direct dependency.</summary>
        Direct = 1,

        /// <summary>The package is reached only through another dependency.</summary>
        Transitive = 2,
    }
}

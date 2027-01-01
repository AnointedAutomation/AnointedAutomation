// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>The package registry an installed package came from.</summary>
    public enum PackageEcosystem
    {
        /// <summary>The ecosystem was not determined.</summary>
        Unknown = 0,

        /// <summary>An npm package from a <c>package-lock.json</c> tree, a <c>.tgz</c> tarball or an npm registry.</summary>
        Npm = 1,

        /// <summary>A NuGet package from an <c>obj/project.assets.json</c> graph or a <c>.nupkg</c> archive.</summary>
        NuGet = 2,
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;

namespace AnointedAutomation.PackageScan
{
    /// <summary>Lists the installed packages one place holds, without reading their contents.</summary>
    public interface IPackageSource
    {
        /// <summary>A short name for the source, used in messages and logs.</summary>
        string Name { get; }

        /// <summary>Lists every package the source knows about, in a stable order.</summary>
        /// <param name="cancellationToken">Cancels the listing.</param>
        /// <returns>The packages, including any that are listed but missing on disk; the scanner never skips them silently.</returns>
        IReadOnlyList<ScannedPackage> ListPackages(CancellationToken cancellationToken);
    }
}

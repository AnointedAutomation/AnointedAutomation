// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.PackageScan
{
    /// <summary>How sure the scan is that a <see cref="NetworkEndpoint"/> value is the destination a package names.</summary>
    public enum EndpointKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,

        /// <summary>The host is written out in the file, as a URL, an address or a plain host name.</summary>
        Literal = 1,

        /// <summary>The host is written out but encoded, as escapes or Base64, and the scan decoded it.</summary>
        Decoded = 2,

        /// <summary>The destination is assembled at run time from parts, so only the static fragment is known. Always listed.</summary>
        Dynamic = 3,
    }
}

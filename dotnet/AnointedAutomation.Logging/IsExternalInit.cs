// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#if NET472
namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Lets record types compile on net472, which does not ship this compiler marker.
    /// </summary>
    internal static class IsExternalInit
    {
        /// <summary>
        /// Names the compiler marker so the type is not empty.
        /// </summary>
        internal const string CompilerMarker = nameof(IsExternalInit);
    }
}
#endif

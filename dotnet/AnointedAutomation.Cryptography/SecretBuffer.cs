// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Allocates the pinned arrays that hold key material, plaintext and intermediate secrets. In debug builds every
    /// allocation is recorded by the internal SecretTrace so tests can prove the buffers are zeroed before they are
    /// released.
    /// </summary>
    internal static class SecretBuffer
    {
        internal static byte[] Allocate(int length)
        {
            byte[] buffer = GC.AllocateUninitializedArray<byte>(length, pinned: true);
#if DEBUG
            SecretTrace.Register(buffer);
#endif
            return buffer;
        }
    }
}

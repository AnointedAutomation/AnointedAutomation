// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// A point on the twisted Edwards curve edwards25519 in extended coordinates (X : Y : Z : T), where x = X / Z,
    /// y = Y / Z and x * y = T / Z.
    /// </summary>
    internal struct EdwardsPoint
    {
        internal FieldElement T;
        internal FieldElement X;
        internal FieldElement Y;
        internal FieldElement Z;
    }
}

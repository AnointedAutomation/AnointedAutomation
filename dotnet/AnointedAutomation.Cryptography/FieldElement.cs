// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// One element of the field GF(2^255 - 19), held as five 51-bit limbs. Every operation here is branch free on the
    /// element's value, so the same instruction sequence runs for any field element.
    /// </summary>
    internal struct FieldElement
    {
        internal ulong L0;
        internal ulong L1;
        internal ulong L2;
        internal ulong L3;
        internal ulong L4;
    }
}

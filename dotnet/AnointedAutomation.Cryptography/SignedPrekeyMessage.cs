// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The byte layout of the signed prekey signature message, so the writer and the verifier share one definition.
    /// </summary>
    internal static class SignedPrekeyMessage
    {
        internal static readonly byte[] Label = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.SignedPrekey");

        internal static int Length
        {
            get
            {
                return Label.Length + 1 + 4 + X25519.KeyLength;
            }
        }
    }
}

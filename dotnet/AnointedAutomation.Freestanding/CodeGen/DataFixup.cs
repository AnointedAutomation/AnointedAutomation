// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public sealed class DataFixup
    {
        public DataFixup(int offset, string targetSymbol)
        {
            this.Offset = offset;
            this.TargetSymbol = targetSymbol ?? throw new ArgumentNullException("targetSymbol");
        }

        public int Offset { get; }

        public string TargetSymbol { get; }
    }
}

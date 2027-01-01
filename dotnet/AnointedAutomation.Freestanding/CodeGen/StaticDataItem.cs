// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public sealed class StaticDataItem
    {
        public StaticDataItem(string name, byte[] initialBytes)
        {
            if (name == null) throw new ArgumentNullException("name");
            if (initialBytes == null) throw new ArgumentNullException("initialBytes");
            this.Name = name;
            this.InitialBytes = initialBytes;
        }

        public string Name { get; }

        public byte[] InitialBytes { get; }
    }
}

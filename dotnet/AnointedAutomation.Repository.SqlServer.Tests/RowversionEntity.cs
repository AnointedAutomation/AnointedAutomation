// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Repository.SqlServer;

namespace AnointedAutomation.Repository.SqlServer.Tests
{

    internal sealed class RowversionEntity
    {
        [SqlIdentity]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        [SqlRowversion]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }

}

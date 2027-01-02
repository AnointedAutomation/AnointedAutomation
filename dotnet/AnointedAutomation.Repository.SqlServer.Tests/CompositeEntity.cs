// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Repository.SqlServer;

namespace AnointedAutomation.Repository.SqlServer.Tests
{

    internal sealed class CompositeEntity
    {
        public string Email { get; set; } = string.Empty;

        [SqlKey]
        public int Number { get; set; }

        [SqlKey]
        public int TenantId { get; set; }

        public string Value { get; set; } = string.Empty;
    }

}

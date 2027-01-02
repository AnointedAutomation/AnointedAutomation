// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Repository.SqlServer;

namespace AnointedAutomation.Repository.SqlServer.Tests
{

    [SqlTable("Order", Schema = "sales")]
    internal sealed class ReservedEntity
    {
        [SqlKey]
        public int Id { get; set; }

        [SqlColumn("Order")]
        public string Order { get; set; } = string.Empty;

        [SqlColumn("Select")]
        public string Selection { get; set; } = string.Empty;
    }

}

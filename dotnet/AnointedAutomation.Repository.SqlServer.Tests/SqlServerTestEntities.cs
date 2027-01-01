// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Repository.SqlServer;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// SQL Server types used by the integration suite: identity output, rowversion concurrency, composite and
    /// natural unique keys, reserved identifiers in a non-default schema, and the full set of mapped CLR types.
    /// </summary>
    internal sealed class Widget
    {
        public decimal Amount { get; set; }

        public string Code { get; set; } = string.Empty;

        public DateTime CreatedUtc { get; set; }

        [SqlIdentity]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Nickname { get; set; }

        public byte[] Payload { get; set; } = Array.Empty<byte>();

        public Guid Token { get; set; }

        public DateTimeOffset When { get; set; }
    }

    internal sealed class RowversionEntity
    {
        [SqlIdentity]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        [SqlRowversion]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }

    internal sealed class CompositeEntity
    {
        public string Email { get; set; } = string.Empty;

        [SqlKey]
        public int Number { get; set; }

        [SqlKey]
        public int TenantId { get; set; }

        public string Value { get; set; } = string.Empty;
    }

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

    internal sealed class UniqueTargetEntity
    {
        [SqlKey]
        public string Email { get; set; } = string.Empty;

        public int Id { get; set; }

        public string Value { get; set; } = string.Empty;
    }

    internal sealed class PagingEntity
    {
        [SqlIdentity]
        public int Id { get; set; }

        public string Value { get; set; } = string.Empty;
    }
}
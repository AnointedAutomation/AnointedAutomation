// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;

namespace AnointedAutomation.ETL.Tests;

/// <summary>Shared response schemas used by incremental test doubles.</summary>
internal static class IncrementalTestSchemas
{
    /// <summary>The source schema used by incremental source doubles.</summary>
    public static DataSchema SourceSchema() => new DataSchema("src", new[] { new FieldSchema("id", FieldType.String, true, null) });

    /// <summary>The target schema used by incremental target doubles.</summary>
    public static DataSchema TargetSchema() => new DataSchema("dst", new[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("name", FieldType.String, false, null) });
}

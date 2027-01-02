// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{

    /// <summary>Input values for creating a <see cref="MigrationPlan"/>.</summary>
    public sealed class MigrationPlanSpec
    {
        /// <summary>Gets or sets apply mode.</summary>
        public ApplyMode ApplyMode { get; set; }
        /// <summary>Gets or sets batch size.</summary>
        public int BatchSize { get; set; }
        /// <summary>Gets or sets duplicate policy.</summary>
        public DuplicatePolicy DuplicatePolicy { get; set; }
        /// <summary>Gets or sets mappings.</summary>
        public IReadOnlyList<FieldMapping> Mappings { get; set; } = Array.Empty<FieldMapping>();
        /// <summary>Gets or sets plan name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets plan version.</summary>
        public string PlanVersion { get; set; } = string.Empty;
        /// <summary>Gets or sets source key field.</summary>
        public string SourceKeyField { get; set; } = string.Empty;
        /// <summary>Gets or sets source schema name.</summary>
        public string SourceSchemaName { get; set; } = string.Empty;
        /// <summary>Gets or sets target key field.</summary>
        public string TargetKeyField { get; set; } = string.Empty;
        /// <summary>Gets or sets target schema.</summary>
        public IReadOnlyList<FieldSchema> TargetSchema { get; set; } = Array.Empty<FieldSchema>();
        /// <summary>Gets or sets target schema name.</summary>
        public string TargetSchemaName { get; set; } = string.Empty;
    }
}

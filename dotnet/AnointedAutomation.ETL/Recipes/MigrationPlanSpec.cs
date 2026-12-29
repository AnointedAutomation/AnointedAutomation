using AnointedAutomation.ETL;
using AnointedAutomation.ETL.Cli;
using System.Collections.Generic;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Input values for creating a MigrationPlan.
    /// </summary>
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
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>Builds a profile from data that a provider already discovered.</summary>
    public static class SchemaProfiler
    {
        /// <summary>Builds a profile from a flat <see cref="DataSchema"/> that carries no provider metadata.</summary>
        /// <param name="schema">Discovered schema; every field becomes one object field.</param>
        /// <param name="kind">Whether the schema is a table or a collection.</param>
        /// <param name="keyFieldName">The field that gives each row its identity.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <returns>The profile.</returns>
        public static SchemaProfile FromDataSchema(DataSchema schema, SchemaObjectKind kind, string keyFieldName, ProviderCapabilities capabilities)
        {
            return FromDataSchema(schema, kind, keyFieldName, capabilities, new Dictionary<string, string>(StringComparer.Ordinal));
        }

        /// <summary>Builds a profile from a flat <see cref="DataSchema"/> and keeps provider metadata as opaque text.</summary>
        /// <param name="schema">Discovered schema; every field becomes one object field.</param>
        /// <param name="kind">Whether the schema is a table or a collection.</param>
        /// <param name="keyFieldName">The field that gives each row its identity.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <param name="providerMetadata">Provider metadata; values are never evaluated.</param>
        /// <returns>The profile.</returns>
        public static SchemaProfile FromDataSchema(DataSchema schema, SchemaObjectKind kind, string keyFieldName, ProviderCapabilities capabilities, IReadOnlyDictionary<string, string> providerMetadata)
        {
            if (schema == null) { throw new ArgumentNullException(nameof(schema)); }
            if (schema.Fields == null) { throw new ArgumentException("The schema must declare its fields.", nameof(schema)); }

            List<FieldProfile> fields = new List<FieldProfile>(schema.Fields.Count);
            for (int i = 0; i < schema.Fields.Count; i++)
            {
                FieldSchema field = schema.Fields[i];
                FieldProfileSpec spec = new FieldProfileSpec
                {
                    IdentifierCaseInsensitive = false,
                    IsArray = false,
                    MaxLength = null,
                    Name = field.Name,
                    NativeType = field.Type.ToString(),
                    Nullable = !field.Required,
                    Precision = null,
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                    Scale = field.Scale,
                    TimeZone = null,
                    Type = field.Type
                };
                fields.Add(new FieldProfile(spec));
            }

            SchemaObjectProfile profile = new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = Array.Empty<ConstraintProfile>(),
                Fields = fields,
                IdentifierCaseInsensitive = false,
                Indexes = Array.Empty<IndexProfile>(),
                KeyFields = new[] { keyFieldName },
                Kind = kind,
                Name = schema.Name,
                ProviderMetadata = providerMetadata,
                References = Array.Empty<ReferenceProfile>()
            });
            return new SchemaProfile(schema.Name, schema.Name, capabilities, new[] { profile });
        }
    }
}

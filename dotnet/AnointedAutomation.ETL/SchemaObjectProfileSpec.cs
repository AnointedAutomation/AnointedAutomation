// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>Input values for creating a <see cref="SchemaObjectProfile"/>.</summary>
    public sealed class SchemaObjectProfileSpec
    {
        /// <summary>Gets or sets the constraints.</summary>
        public IReadOnlyList<ConstraintProfile> Constraints { get; set; } = Array.Empty<ConstraintProfile>();
        /// <summary>Gets or sets the fields.</summary>
        public IReadOnlyList<FieldProfile> Fields { get; set; } = Array.Empty<FieldProfile>();
        /// <summary>Gets or sets whether the provider compares identifiers without case.</summary>
        public bool IdentifierCaseInsensitive { get; set; }
        /// <summary>Gets or sets the indexes.</summary>
        public IReadOnlyList<IndexProfile> Indexes { get; set; } = Array.Empty<IndexProfile>();
        /// <summary>Gets or sets the key field names (one member for a single key, more for a composite key).</summary>
        public IReadOnlyList<string> KeyFields { get; set; } = Array.Empty<string>();
        /// <summary>Gets or sets the object kind.</summary>
        public SchemaObjectKind Kind { get; set; }
        /// <summary>Gets or sets the object name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets provider-specific metadata; values are never SQL or expressions.</summary>
        public IReadOnlyDictionary<string, string> ProviderMetadata { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>Gets or sets the references that start at this object.</summary>
        public IReadOnlyList<ReferenceProfile> References { get; set; } = Array.Empty<ReferenceProfile>();
    }
}

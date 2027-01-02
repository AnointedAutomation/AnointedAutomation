// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>Input values for creating a <see cref="FieldProfile"/>.</summary>
    public sealed class FieldProfileSpec
    {
        /// <summary>Gets or sets whether the provider compares identifiers without case.</summary>
        public bool IdentifierCaseInsensitive { get; set; }
        /// <summary>Gets or sets whether the field holds a list of values.</summary>
        public bool IsArray { get; set; }
        /// <summary>Gets or sets the maximum length in characters for text/binary.</summary>
        public int? MaxLength { get; set; }
        /// <summary>Gets or sets the provider type name exactly as the provider reports it.</summary>
        public string NativeType { get; set; } = string.Empty;
        /// <summary>Gets or sets the field name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets whether the field accepts null.</summary>
        public bool Nullable { get; set; }
        /// <summary>Gets or sets the total number of decimal digits for <see cref="FieldType.Decimal"/>, when the provider declares it.</summary>
        public int? Precision { get; set; }
        /// <summary>Gets or sets provider-specific metadata; values are never SQL or expressions.</summary>
        public IReadOnlyDictionary<string, string> ProviderMetadata { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>Gets or sets the decimal scale for <see cref="FieldType.Decimal"/>.</summary>
        public int? Scale { get; set; }
        /// <summary>Gets or sets the declared time zone identifier of a <see cref="FieldType.DateTimeUtc"/> field, or null when the provider declares none.</summary>
        public string? TimeZone { get; set; }
        /// <summary>Gets or sets the provider-neutral type.</summary>
        public FieldType Type { get; set; }
    }
}

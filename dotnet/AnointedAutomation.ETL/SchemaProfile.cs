// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{
    /// <summary>The shape a schema object has in its provider.</summary>
    public enum SchemaObjectKind
    {
        /// <summary>The kind was not declared.</summary>
        Unknown = 0,
        /// <summary>A relational table.</summary>
        Table = 1,
        /// <summary>A document collection.</summary>
        Collection = 2
    }

    /// <summary>What a provider does to a referencing row when the referenced row changes.</summary>
    public enum ReferenceAction
    {
        /// <summary>The action was not declared.</summary>
        Unknown = 0,
        /// <summary>Reject the change when dependent rows exist; defer the check to the end of the statement.</summary>
        NoAction = 1,
        /// <summary>Reject the change when dependent rows exist.</summary>
        Restrict = 2,
        /// <summary>Apply the same change to dependent rows.</summary>
        Cascade = 3,
        /// <summary>Set the referencing fields to null.</summary>
        SetNull = 4
    }

    /// <summary>The kind of a declared schema constraint.</summary>
    public enum ConstraintKind
    {
        /// <summary>The kind was not declared.</summary>
        Unknown = 0,
        /// <summary>Primary key.</summary>
        PrimaryKey = 1,
        /// <summary>Foreign key.</summary>
        ForeignKey = 2,
        /// <summary>Unique values.</summary>
        Unique = 3,
        /// <summary>Value must not be null.</summary>
        NotNull = 4,
        /// <summary>Provider rule; the detail text is kept and never evaluated.</summary>
        Check = 5
    }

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

    /// <summary>One discovered field: provider type, provider-neutral type and provider metadata.</summary>
    public sealed class FieldProfile
    {
        /// <summary>Creates a field profile.</summary>
        /// <param name="spec">Field values.</param>
        public FieldProfile(FieldProfileSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.Name)) { throw new ArgumentException("The field name must not be empty.", nameof(spec)); }
            if (spec.Type == FieldType.Unknown) { throw new ArgumentException("The field type must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.NativeType)) { throw new ArgumentException("The native type must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.MaxLength != null && spec.MaxLength.Value < 1) { throw new ArgumentOutOfRangeException(nameof(spec), "The maximum length of '" + spec.Name + "' must be at least 1."); }
            if (spec.ProviderMetadata == null) { throw new ArgumentNullException(nameof(spec), "The provider metadata must be supplied; use an empty dictionary when the provider has none."); }
            ValidateNumericShape(spec);
            ValidateTimeZoneShape(spec);

            IdentifierCaseInsensitive = spec.IdentifierCaseInsensitive;
            IsArray = spec.IsArray;
            MaxLength = spec.MaxLength;
            Name = spec.Name;
            NativeType = spec.NativeType;
            Nullable = spec.Nullable;
            Precision = spec.Precision;
            ProviderMetadata = CopyMetadata(spec.ProviderMetadata, spec.Name);
            Scale = spec.Scale;
            TimeZone = spec.TimeZone;
            Type = spec.Type;
        }

        /// <summary>Gets whether the provider compares this identifier without case.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool IdentifierCaseInsensitive { get; }

        /// <summary>Gets whether the field holds a list of values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool IsArray { get; }

        /// <summary>Gets the maximum length for text/binary, or null when the provider has no limit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int? MaxLength { get; }

        /// <summary>Gets the field name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the provider type name exactly as the provider reports it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string NativeType { get; }

        /// <summary>Gets whether the field accepts null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Nullable { get; }

        /// <summary>Gets the total decimal digits, or null when the provider declares no precision.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int? Precision { get; }

        /// <summary>Gets provider-specific metadata (collation, storage class, and so on); never evaluated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyDictionary<string, string> ProviderMetadata { get; }

        /// <summary>Gets the decimal scale, or null when the provider declares none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public int? Scale { get; }

        /// <summary>Gets the declared time zone identifier of a datetime field, or null when the provider declares none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public string? TimeZone { get; }

        /// <summary>Gets the provider-neutral type.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public FieldType Type { get; }

        private static IReadOnlyDictionary<string, string> CopyMetadata(IReadOnlyDictionary<string, string> metadata, string fieldName)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in metadata)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) { throw new ArgumentException("The provider metadata of '" + fieldName + "' has an empty key.", nameof(metadata)); }
                if (pair.Value == null) { throw new ArgumentException("The provider metadata key '" + pair.Key + "' of '" + fieldName + "' has no value.", nameof(metadata)); }
                copy.Add(pair.Key, pair.Value);
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }

        private static void ValidateNumericShape(FieldProfileSpec spec)
        {
            if (spec.Type == FieldType.Decimal)
            {
                ValidateDecimalShape(spec);
                return;
            }

            if (spec.Scale != null) { throw new ArgumentException("Scale is only valid for Decimal field '" + spec.Name + "'.", nameof(spec)); }
            if (spec.Precision != null) { throw new ArgumentException("Precision is only valid for Decimal field '" + spec.Name + "'.", nameof(spec)); }
        }

        private static void ValidateTimeZoneShape(FieldProfileSpec spec)
        {
            if (spec.TimeZone == null) { return; }
            if (spec.Type != FieldType.DateTimeUtc) { throw new ArgumentException("TimeZone is only valid for DateTimeUtc field '" + spec.Name + "'.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.TimeZone)) { throw new ArgumentException("The time zone of '" + spec.Name + "' must not be empty; use null when it is not declared.", nameof(spec)); }
        }

        private static void ValidateDecimalShape(FieldProfileSpec spec)
        {
            if (spec.Scale == null || spec.Scale.Value < 0 || spec.Scale.Value > 28) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' requires a scale from 0 to 28."); }
            if (spec.Precision == null) { return; }
            if (spec.Precision.Value < 1) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' requires a precision of at least 1 when it is declared."); }
            if (spec.Scale.Value > spec.Precision.Value) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' has a scale larger than its precision."); }
        }
    }

    /// <summary>One discovered index.</summary>
    public sealed class IndexProfile
    {
        /// <summary>Creates an index profile.</summary>
        /// <param name="name">Index name.</param>
        /// <param name="fields">Indexed field names in declared order.</param>
        /// <param name="unique">True when values must be unique.</param>
        public IndexProfile(string name, IReadOnlyList<string> fields, bool unique)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The index name must not be empty.", nameof(name)); }
            Fields = ProfileNames.Copy(fields, "The index '" + name + "'");
            Name = name;
            Unique = unique;
        }

        /// <summary>Gets the indexed field names in declared order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Fields { get; }

        /// <summary>Gets the index name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets whether values must be unique.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Unique { get; }
    }

    /// <summary>One discovered foreign-key style reference.</summary>
    public sealed class ReferenceProfile
    {
        /// <summary>Creates a reference profile.</summary>
        /// <param name="name">Reference name.</param>
        /// <param name="fromObject">Referencing object name.</param>
        /// <param name="fromFields">Referencing field names.</param>
        /// <param name="toObject">Referenced object name.</param>
        /// <param name="toFields">Referenced field names.</param>
        /// <param name="onDelete">Action on referenced delete.</param>
        /// <param name="onUpdate">Action on referenced update.</param>
        public ReferenceProfile(string name, string fromObject, IReadOnlyList<string> fromFields, string toObject, IReadOnlyList<string> toFields, ReferenceAction onDelete, ReferenceAction onUpdate)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The reference name must not be empty.", nameof(name)); }
            if (string.IsNullOrWhiteSpace(fromObject)) { throw new ArgumentException("The referencing object must not be empty.", nameof(fromObject)); }
            if (string.IsNullOrWhiteSpace(toObject)) { throw new ArgumentException("The referenced object must not be empty.", nameof(toObject)); }
            if (onDelete == ReferenceAction.Unknown) { throw new ArgumentException("The delete action of '" + name + "' must be specified.", nameof(onDelete)); }
            if (onUpdate == ReferenceAction.Unknown) { throw new ArgumentException("The update action of '" + name + "' must be specified.", nameof(onUpdate)); }
            FromFields = ProfileNames.Copy(fromFields, "The reference '" + name + "'");
            ToFields = ProfileNames.Copy(toFields, "The reference '" + name + "'");
            if (FromFields.Count != ToFields.Count) { throw new ArgumentException("The reference '" + name + "' must have the same number of referencing and referenced fields.", nameof(toFields)); }

            FromObject = fromObject;
            Name = name;
            OnDelete = onDelete;
            OnUpdate = onUpdate;
            ToObject = toObject;
        }

        /// <summary>Gets the referencing field names.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> FromFields { get; }

        /// <summary>Gets the referencing object name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FromObject { get; }

        /// <summary>Gets the reference name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the action on referenced delete.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public ReferenceAction OnDelete { get; }

        /// <summary>Gets the action on referenced update.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ReferenceAction OnUpdate { get; }

        /// <summary>Gets the referenced field names.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> ToFields { get; }

        /// <summary>Gets the referenced object name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string ToObject { get; }
    }

    /// <summary>One discovered constraint. Check details are kept as opaque text and never evaluated.</summary>
    public sealed class ConstraintProfile
    {
        /// <summary>Creates a constraint profile.</summary>
        /// <param name="name">Constraint name.</param>
        /// <param name="kind">Constraint kind.</param>
        /// <param name="fields">Constrained field names.</param>
        /// <param name="detail">Opaque provider text for a check, or an empty string for other kinds.</param>
        public ConstraintProfile(string name, ConstraintKind kind, IReadOnlyList<string> fields, string detail)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The constraint name must not be empty.", nameof(name)); }
            if (kind == ConstraintKind.Unknown) { throw new ArgumentException("The constraint kind of '" + name + "' must be specified.", nameof(kind)); }
            if (detail == null) { throw new ArgumentNullException(nameof(detail), "Use an empty string when the constraint has no detail text."); }
            if (kind == ConstraintKind.Check && string.IsNullOrWhiteSpace(detail)) { throw new ArgumentException("The check constraint '" + name + "' must keep its provider text.", nameof(detail)); }
            if (kind != ConstraintKind.Check && detail.Length > 0) { throw new ArgumentException("Only a check constraint keeps detail text; '" + name + "' is " + kind + ".", nameof(detail)); }
            Detail = detail;
            Fields = ProfileNames.Copy(fields, "The constraint '" + name + "'");
            Kind = kind;
            Name = name;
        }

        /// <summary>Gets the opaque provider text; it is never evaluated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Detail { get; }

        /// <summary>Gets the constrained field names.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> Fields { get; }

        /// <summary>Gets the constraint kind.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ConstraintKind Kind { get; }

        /// <summary>Gets the constraint name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
    }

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

    /// <summary>One discovered table or collection with its keys, indexes, references and constraints.</summary>
    public sealed class SchemaObjectProfile
    {
        /// <summary>Creates an object profile.</summary>
        /// <param name="spec">Object values.</param>
        public SchemaObjectProfile(SchemaObjectProfileSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.Name)) { throw new ArgumentException("The object name must not be empty.", nameof(spec)); }
            if (spec.Kind == SchemaObjectKind.Unknown) { throw new ArgumentException("The object kind must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.ProviderMetadata == null) { throw new ArgumentNullException(nameof(spec), "The provider metadata must be supplied; use an empty dictionary when the provider has none."); }

            Constraints = ProfileLists.Copy(spec.Constraints, "The constraints of '" + spec.Name + "'");
            Fields = ProfileLists.Copy(spec.Fields, "The fields of '" + spec.Name + "'");
            if (Fields.Count == 0) { throw new ArgumentException("The object '" + spec.Name + "' must declare at least one field.", nameof(spec)); }
            Indexes = ProfileLists.Copy(spec.Indexes, "The indexes of '" + spec.Name + "'");
            References = ProfileLists.Copy(spec.References, "The references of '" + spec.Name + "'");
            IdentifierCaseInsensitive = spec.IdentifierCaseInsensitive;
            Name = spec.Name;
            Kind = spec.Kind;
            KeyFields = ProfileNames.Copy(spec.KeyFields, "The key of '" + spec.Name + "'");
            if (KeyFields.Count == 0) { throw new ArgumentException("The object '" + spec.Name + "' must declare at least one key field.", nameof(spec)); }
            ProviderMetadata = ProfileMetadata.Copy(spec.ProviderMetadata, spec.Name);

            ValidateDistinctFieldNames(spec);
            ValidateKeyFields();
            for (int i = 0; i < Indexes.Count; i++) { RequireFields(Indexes[i].Fields, "The index '" + Indexes[i].Name + "'"); }
            for (int i = 0; i < Constraints.Count; i++) { RequireFields(Constraints[i].Fields, "The constraint '" + Constraints[i].Name + "'"); }
            ValidateReferences();
        }

        /// <summary>Gets the constraints.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<ConstraintProfile> Constraints { get; }

        /// <summary>Gets the fields.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<FieldProfile> Fields { get; }

        /// <summary>Gets whether the provider compares identifiers without case.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool IdentifierCaseInsensitive { get; }

        /// <summary>Gets the indexes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<IndexProfile> Indexes { get; }

        /// <summary>Gets the key field names.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> KeyFields { get; }

        /// <summary>Gets the object kind.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public SchemaObjectKind Kind { get; }

        /// <summary>Gets the object name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets provider-specific metadata; never evaluated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyDictionary<string, string> ProviderMetadata { get; }

        /// <summary>Gets the references that start at this object.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<ReferenceProfile> References { get; }

        /// <summary>Finds a field by name using the identifier case rule of this object.</summary>
        /// <param name="name">Field name.</param>
        /// <returns>The field, or null when it is absent.</returns>
        public FieldProfile? FindField(string name)
        {
            if (name == null) { throw new ArgumentNullException(nameof(name)); }
            for (int i = 0; i < Fields.Count; i++)
            {
                if (string.Equals(Fields[i].Name, name, FieldComparison)) { return Fields[i]; }
            }

            return null;
        }

        private void ValidateDistinctFieldNames(SchemaObjectProfileSpec spec)
        {
            HashSet<string> names = new HashSet<string>(FieldComparer);
            for (int i = 0; i < Fields.Count; i++)
            {
                if (!names.Add(Fields[i].Name)) { throw new ArgumentException("The object '" + spec.Name + "' declares the field '" + Fields[i].Name + "' more than once.", nameof(spec)); }
            }
        }

        private void ValidateKeyFields()
        {
            for (int i = 0; i < KeyFields.Count; i++) { RequireField(KeyFields[i], "The key"); }
        }

        private void ValidateReferences()
        {
            for (int i = 0; i < References.Count; i++)
            {
                ReferenceProfile reference = References[i];
                if (!string.Equals(reference.FromObject, Name, FieldComparison)) { throw new ArgumentException("The reference '" + reference.Name + "' must start at '" + Name + "'."); }
                RequireFields(reference.FromFields, "The reference '" + reference.Name + "'");
            }
        }

        internal StringComparison FieldComparison
        {
            get { return IdentifierCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal; }
        }

        internal IEqualityComparer<string> FieldComparer
        {
            get { return IdentifierCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal; }
        }

        private void RequireField(string fieldName, string owner)
        {
            if (FindField(fieldName) == null) { throw new ArgumentException(owner + " names the field '" + fieldName + "', which is not declared by '" + Name + "'.", nameof(fieldName)); }
        }

        private void RequireFields(IReadOnlyList<string> fieldNames, string owner)
        {
            if (fieldNames.Count == 0) { throw new ArgumentException(owner + " must name at least one field.", nameof(fieldNames)); }
            for (int i = 0; i < fieldNames.Count; i++) { RequireField(fieldNames[i], owner); }
        }
    }

    /// <summary>A stable, provider-neutral fingerprint plus every provider detail of a discovered schema.</summary>
    public sealed class SchemaProfile
    {
        /// <summary>Creates a schema profile.</summary>
        /// <param name="name">Profile name.</param>
        /// <param name="providerName">Provider name.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <param name="objects">Discovered tables/collections.</param>
        public SchemaProfile(string name, string providerName, ProviderCapabilities capabilities, IReadOnlyList<SchemaObjectProfile> objects)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The profile name must not be empty.", nameof(name)); }
            if (string.IsNullOrWhiteSpace(providerName)) { throw new ArgumentException("The provider name must not be empty.", nameof(providerName)); }
            if (capabilities == null) { throw new ArgumentNullException(nameof(capabilities)); }
            Objects = ProfileLists.Copy(objects, "The schema profile");
            if (Objects.Count == 0) { throw new ArgumentException("The schema profile must declare at least one object.", nameof(objects)); }

            Capabilities = capabilities;
            Name = name;
            ProviderName = providerName;
            Dictionary<string, SchemaObjectProfile> byName = new Dictionary<string, SchemaObjectProfile>(StringComparer.Ordinal);
            for (int i = 0; i < Objects.Count; i++)
            {
                if (!byName.TryAdd(Objects[i].Name, Objects[i])) { throw new ArgumentException("The schema profile declares the object '" + Objects[i].Name + "' more than once.", nameof(objects)); }
            }
        }

        /// <summary>Gets the provider capabilities.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ProviderCapabilities Capabilities { get; }

        /// <summary>Gets the profile name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the tables/collections.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<SchemaObjectProfile> Objects { get; }

        /// <summary>Gets the provider name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ProviderName { get; }

        /// <summary>Finds an object by exact name.</summary>
        /// <param name="name">Object name.</param>
        /// <returns>The object, or null when it is absent.</returns>
        public SchemaObjectProfile? FindObject(string name)
        {
            if (name == null) { throw new ArgumentNullException(nameof(name)); }
            for (int i = 0; i < Objects.Count; i++)
            {
                if (string.Equals(Objects[i].Name, name, StringComparison.Ordinal)) { return Objects[i]; }
            }

            return null;
        }

        /// <summary>Returns a stable fingerprint of the whole profile (shape, keys, references, metadata and capabilities).</summary>
        /// <returns>Uppercase SHA-256 hex text.</returns>
        public string Fingerprint()
        {
            List<SchemaObjectProfile> ordered = new List<SchemaObjectProfile>(Objects);
            ordered.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream))
                {
                    WriteFingerprint(writer, ordered);
                }

                return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
            }
        }

        /// <summary>Finds an object by name or throws with a clear message.</summary>
        /// <param name="name">Object name.</param>
        /// <returns>The object.</returns>
        public SchemaObjectProfile RequireObject(string name)
        {
            SchemaObjectProfile? found = FindObject(name);
            if (found == null) { throw new ArgumentException("The schema profile '" + Name + "' has no object named '" + name + "'.", nameof(name)); }
            return found;
        }

        private void WriteFingerprint(Utf8JsonWriter writer, List<SchemaObjectProfile> ordered)
        {
            writer.WriteStartObject();
            writer.WriteString("name", Name);
            writer.WriteString("provider", ProviderName);
            writer.WriteBoolean("canRead", Capabilities.CanRead);
            writer.WriteBoolean("canWrite", Capabilities.CanWrite);
            writer.WriteBoolean("canUpsert", Capabilities.CanUpsert);
            writer.WriteBoolean("canReadBack", Capabilities.CanReadBack);
            writer.WriteBoolean("supportsTransactions", Capabilities.SupportsTransactions);
            writer.WriteStartArray("objects");
            for (int i = 0; i < ordered.Count; i++) { WriteObject(writer, ordered[i]); }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteObject(Utf8JsonWriter writer, SchemaObjectProfile profile)
        {
            writer.WriteStartObject();
            writer.WriteString("name", profile.Name);
            writer.WriteNumber("kind", (int)profile.Kind);
            writer.WriteBoolean("identifierCaseInsensitive", profile.IdentifierCaseInsensitive);
            writer.WriteStartArray("keys");
            List<string> keys = SortedNames(profile.KeyFields);
            for (int i = 0; i < keys.Count; i++) { writer.WriteStringValue(keys[i]); }
            writer.WriteEndArray();
            writer.WriteStartArray("fields");
            List<FieldProfile> fields = new List<FieldProfile>(profile.Fields);
            fields.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < fields.Count; i++) { WriteField(writer, fields[i]); }
            writer.WriteEndArray();
            writer.WriteStartArray("indexes");
            List<IndexProfile> indexes = new List<IndexProfile>(profile.Indexes);
            indexes.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < indexes.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", indexes[i].Name);
                writer.WriteBoolean("unique", indexes[i].Unique);
                WriteNames(writer, "fields", indexes[i].Fields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("references");
            List<ReferenceProfile> references = new List<ReferenceProfile>(profile.References);
            references.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < references.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", references[i].Name);
                writer.WriteString("fromObject", references[i].FromObject);
                writer.WriteString("toObject", references[i].ToObject);
                writer.WriteNumber("onDelete", (int)references[i].OnDelete);
                writer.WriteNumber("onUpdate", (int)references[i].OnUpdate);
                WriteNames(writer, "fromFields", references[i].FromFields);
                WriteNames(writer, "toFields", references[i].ToFields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("constraints");
            List<ConstraintProfile> constraints = new List<ConstraintProfile>(profile.Constraints);
            constraints.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < constraints.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", constraints[i].Name);
                writer.WriteNumber("kind", (int)constraints[i].Kind);
                writer.WriteString("detail", constraints[i].Detail);
                WriteNames(writer, "fields", constraints[i].Fields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            WriteMetadata(writer, profile.ProviderMetadata);
            writer.WriteEndObject();
        }

        private static void WriteField(Utf8JsonWriter writer, FieldProfile field)
        {
            writer.WriteStartObject();
            writer.WriteString("name", field.Name);
            writer.WriteNumber("type", (int)field.Type);
            writer.WriteString("nativeType", field.NativeType);
            writer.WriteBoolean("nullable", field.Nullable);
            writer.WriteBoolean("isArray", field.IsArray);
            writer.WriteBoolean("identifierCaseInsensitive", field.IdentifierCaseInsensitive);
            WriteNullableNumber(writer, "maxLength", field.MaxLength);
            WriteNullableNumber(writer, "precision", field.Precision);
            WriteNullableNumber(writer, "scale", field.Scale);
            writer.WriteString("timeZone", field.TimeZone);
            WriteMetadata(writer, field.ProviderMetadata);
            writer.WriteEndObject();
        }

        private static void WriteNullableNumber(Utf8JsonWriter writer, string name, int? value)
        {
            if (value == null) { writer.WriteNull(name); }
            else { writer.WriteNumber(name, value.Value); }
        }

        private static void WriteNames(Utf8JsonWriter writer, string name, IReadOnlyList<string> names)
        {
            writer.WriteStartArray(name);
            for (int i = 0; i < names.Count; i++) { writer.WriteStringValue(names[i]); }
            writer.WriteEndArray();
        }

        private static void WriteMetadata(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> metadata)
        {
            List<KeyValuePair<string, string>> pairs = new List<KeyValuePair<string, string>>(metadata);
            pairs.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
            writer.WriteStartObject("providerMetadata");
            for (int i = 0; i < pairs.Count; i++) { writer.WriteString(pairs[i].Key, pairs[i].Value); }
            writer.WriteEndObject();
        }

        private static List<string> SortedNames(IReadOnlyList<string> names)
        {
            List<string> sorted = new List<string>(names);
            sorted.Sort(string.CompareOrdinal);
            return sorted;
        }
    }

    internal static class ProfileNames
    {
        internal static IReadOnlyList<string> Copy(IReadOnlyList<string> names, string owner)
        {
            if (names == null) { throw new ArgumentNullException(nameof(names)); }
            List<string> copy = new List<string>(names.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < names.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i])) { throw new ArgumentException(owner + " has an empty name.", nameof(names)); }
                if (!seen.Add(names[i])) { throw new ArgumentException(owner + " names '" + names[i] + "' more than once.", nameof(names)); }
                copy.Add(names[i]);
            }

            return new ReadOnlyCollection<string>(copy);
        }
    }

    internal static class ProfileLists
    {
        internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string owner)
            where T : class
        {
            if (items == null) { throw new ArgumentNullException(nameof(items)); }
            List<T> copy = new List<T>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) { throw new ArgumentException(owner + " contains a null entry.", nameof(items)); }
                copy.Add(items[i]);
            }

            return new ReadOnlyCollection<T>(copy);
        }
    }

    internal static class ProfileMetadata
    {
        internal static IReadOnlyDictionary<string, string> Copy(IReadOnlyDictionary<string, string> metadata, string owner)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in metadata)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) { throw new ArgumentException(owner + " has provider metadata with an empty key.", nameof(metadata)); }
                if (pair.Value == null) { throw new ArgumentException(owner + " has no value for provider metadata '" + pair.Key + "'.", nameof(metadata)); }
                copy.Add(pair.Key, pair.Value);
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }
    }
}

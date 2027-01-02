// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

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
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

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
}

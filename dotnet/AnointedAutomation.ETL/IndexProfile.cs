// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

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
}

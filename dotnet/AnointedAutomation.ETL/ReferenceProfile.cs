// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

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
}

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

    /// <summary>Schema discovered or declared for a source/target.</summary>
    public sealed class DataSchema
    {
        /// <summary>Creates a schema.</summary>
        /// <param name="name">Schema/resource name.</param>
        /// <param name="fields">Fields.</param>
        public DataSchema(string name, IReadOnlyList<FieldSchema> fields)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The schema name must not be empty.", nameof(name));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            List<FieldSchema> copy = new List<FieldSchema>(fields.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fields.Count; i++)
            {
                FieldSchema field = fields[i];
                if (field == null)
                {
                    throw new ArgumentException("The schema contains a null field.", nameof(fields));
                }

                if (!names.Add(field.Name))
                {
                    throw new ArgumentException("The schema contains duplicate field '" + field.Name + "'.", nameof(fields));
                }

                copy.Add(field);
            }

            Name = name;
            Fields = new ReadOnlyCollection<FieldSchema>(copy);
        }

        /// <summary>Gets the fields.</summary>
        [JsonPropertyOrder(1)]
        public IReadOnlyList<FieldSchema> Fields { get; }

        /// <summary>Gets the schema name.</summary>
        [JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Returns a stable fingerprint for plan validation.</summary>
        public string Fingerprint()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Name);
            sb.Append('|');
            for (int i = 0; i < Fields.Count; i++)
            {
                FieldSchema field = Fields[i];
                if (i > 0)
                {
                    sb.Append(';');
                }

                sb.Append(field.Name);
                sb.Append(':');
                sb.Append(field.Type);
                sb.Append(':');
                sb.Append(field.Required ? "1" : "0");
                sb.Append(':');
                sb.Append(field.Scale.HasValue ? field.Scale.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty);
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }
    }
}

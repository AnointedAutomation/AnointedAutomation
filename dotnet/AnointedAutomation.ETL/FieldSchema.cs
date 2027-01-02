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

    /// <summary>One declared field in a schema/capability description.</summary>
    public sealed class FieldSchema
    {
        /// <summary>Creates a field schema.</summary>
        /// <param name="name">Field name.</param>
        /// <param name="type">Declared type.</param>
        /// <param name="required">True when null/missing is invalid for target apply.</param>
        /// <param name="scale">Decimal scale when <paramref name="type"/> is Decimal.</param>
        public FieldSchema(string name, FieldType type, bool required, int? scale)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The field name must not be empty.", nameof(name));
            }

            if (type == FieldType.Unknown)
            {
                throw new ArgumentException("The field type must be specified for '" + name + "'.", nameof(type));
            }

            if (type == FieldType.Decimal)
            {
                if (scale == null || scale.Value < 0 || scale.Value > 28)
                {
                    throw new ArgumentOutOfRangeException(nameof(scale), "Decimal field '" + name + "' requires a scale from 0 to 28.");
                }
            }
            else if (scale != null)
            {
                throw new ArgumentException("Scale is only valid for Decimal field '" + name + "'.", nameof(scale));
            }

            if (type == FieldType.Decimal && scale == null)
            {
                throw new ArgumentOutOfRangeException(nameof(scale), "Decimal field '" + name + "' requires a scale from 0 to 28.");
            }

            Name = name;
            Type = type;
            Required = required;
            Scale = scale;
        }

        /// <summary>Gets the field name.</summary>
        [JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets whether the field is required.</summary>
        [JsonPropertyOrder(2)]
        public bool Required { get; }

        /// <summary>Gets the decimal scale.</summary>
        [JsonPropertyOrder(3)]
        public int? Scale { get; }

        /// <summary>Gets the declared type.</summary>
        [JsonPropertyOrder(1)]
        public FieldType Type { get; }
    }
}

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

    /// <summary>
    /// Counts of the JSON value kinds observed in one sampled field, checked against the declared field. No value is
    /// ever recorded.
    /// </summary>
    public sealed class FieldValueKindCounts
    {
        /// <summary>Creates observed value kind counts and checks them against the declared field.</summary>
        /// <param name="declaredType">The declared provider-neutral type of the field.</param>
        /// <param name="isArray">True when the declared field holds a list of values.</param>
        /// <param name="text">Records whose value is a JSON string.</param>
        /// <param name="number">Records whose value is a JSON number.</param>
        /// <param name="boolean">Records whose value is true or false.</param>
        /// <param name="array">Records whose value is a JSON array.</param>
        /// <param name="objects">Records whose value is a JSON object.</param>
        public FieldValueKindCounts(FieldType declaredType, bool isArray, long text, long number, long boolean, long array, long objects)
        {
            if (declaredType == FieldType.Unknown) { throw new ArgumentException("The declared field type must be specified.", nameof(declaredType)); }
            if (text < 0 || number < 0 || boolean < 0 || array < 0 || objects < 0) { throw new ArgumentOutOfRangeException(nameof(text), "The value kind counts must not be negative."); }
            DeclaredType = declaredType;
            IsArray = isArray;
            Text = text;
            Number = number;
            Boolean = boolean;
            Array = array;
            Object = objects;
            TypeMismatch = !MatchesDeclaredShape();
        }

        /// <summary>Gets the count of observed JSON arrays.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long Array { get; }

        /// <summary>Gets the count of observed true/false values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long Boolean { get; }

        /// <summary>Gets the declared provider-neutral type the counts are checked against.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public FieldType DeclaredType { get; }

        /// <summary>Gets whether the declared field holds a list of values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool IsArray { get; }

        /// <summary>Gets the count of observed JSON numbers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long Number { get; }

        /// <summary>Gets the count of observed JSON objects.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public long Object { get; }

        /// <summary>Gets the count of observed JSON strings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long Text { get; }

        /// <summary>Gets whether an observed value kind does not fit the declared type and list shape, such as numbers in a declared string field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool TypeMismatch { get; }

        /// <summary>The value kinds a declared field accepts.</summary>
        [Flags]
        private enum KindMask
        {
            None = 0,
            Text = 1,
            Number = 2,
            Boolean = 4,
            Array = 8,
            Object = 16
        }

        private static readonly IReadOnlyDictionary<FieldType, KindMask> ScalarKinds =
            new Dictionary<FieldType, KindMask>
            {
                { FieldType.Json, KindMask.Text | KindMask.Number | KindMask.Boolean | KindMask.Array | KindMask.Object },
                { FieldType.String, KindMask.Text },
                { FieldType.DateTimeUtc, KindMask.Text },
                { FieldType.Binary, KindMask.Text },
                { FieldType.Integer, KindMask.Number },
                { FieldType.Decimal, KindMask.Number },
                { FieldType.Boolean, KindMask.Boolean }
            };

        private bool MatchesDeclaredShape()
        {
            return (ObservedKinds() & ~AllowedKinds()) == 0;
        }

        private KindMask AllowedKinds()
        {
            if (IsArray) { return KindMask.Array; }
            if (!ScalarKinds.TryGetValue(DeclaredType, out KindMask allowed))
            {
                throw new InvalidOperationException("The declared field type '" + DeclaredType + "' has no value kind rule.");
            }

            return allowed;
        }

        private KindMask ObservedKinds()
        {
            KindMask observed = KindMask.None;
            if (Text > 0) { observed |= KindMask.Text; }
            if (Number > 0) { observed |= KindMask.Number; }
            if (Boolean > 0) { observed |= KindMask.Boolean; }
            if (Array > 0) { observed |= KindMask.Array; }
            if (Object > 0) { observed |= KindMask.Object; }
            return observed;
        }
    }
}

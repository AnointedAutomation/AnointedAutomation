// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>Stable sort comparer: missing values last, then null values last, then typed value order and original sequence.</summary>
    internal sealed class TransformationSortComparer : IComparer<RowSequence>
    {
        private readonly bool[] ascending;
        private readonly FieldSchema[] fields;
        private readonly string stepName;

        public TransformationSortComparer(DataSchema schema, IReadOnlyList<SortKeySpec> keys, string stepName)
        {
            this.stepName = stepName;
            fields = new FieldSchema[keys.Count];
            ascending = new bool[keys.Count];
            for (int index = 0; index < keys.Count; index++)
            {
                fields[index] = TransformationValues.RequireField(schema, keys[index].Field, stepName);
                ascending[index] = keys[index].Ascending;
            }
        }

        public int Compare(RowSequence? x, RowSequence? y)
        {
            if (x == null || y == null)
            {
                throw new ArgumentException("Sort entries must not be null.");
            }

            for (int index = 0; index < fields.Length; index++)
            {
                int result = CompareField(x, y, fields[index], index);
                if (result != 0)
                {
                    return result;
                }
            }

            return x.Sequence.CompareTo(y.Sequence);
        }

        private int CompareField(RowSequence x, RowSequence y, FieldSchema field, int keyIndex)
        {
            JsonNode? xNode;
            JsonNode? yNode;
            bool xPresent = x.Row.TryGetPropertyValue(field.Name, out xNode);
            bool yPresent = y.Row.TryGetPropertyValue(field.Name, out yNode);
            int presence = ComparePresence(xPresent, xNode, yPresent, yNode);
            if (presence != 0)
            {
                return presence;
            }

            if (!xPresent || xNode == null)
            {
                return 0;
            }

            object xValue = TransformationValues.ReadTyped(xNode, field, (int)Math.Min(x.Sequence, int.MaxValue), stepName);
            object yValue = TransformationValues.ReadTyped(yNode!, field, (int)Math.Min(y.Sequence, int.MaxValue), stepName);
            int comparison = TransformationValues.CompareTyped(xValue, yValue, field.Type);
            return ascending[keyIndex] ? comparison : -comparison;
        }

        private static int ComparePresence(bool xPresent, JsonNode? xNode, bool yPresent, JsonNode? yNode)
        {
            if (!xPresent && !yPresent)
            {
                return 0;
            }

            if (!xPresent)
            {
                return 1;
            }

            if (!yPresent)
            {
                return -1;
            }

            if (xNode == null && yNode == null)
            {
                return 0;
            }

            if (xNode == null)
            {
                return 1;
            }

            if (yNode == null)
            {
                return -1;
            }

            return 0;
        }
    }
}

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
    /// <summary>Typed value conversion, canonical keys and rule condition compilation shared by the transformation steps.</summary>
    internal static class TransformationValues
    {
        private const string CastToPrefix = "Cast to ";
        private const string InvalidDataPrefix = "Value in field '";

        public static FieldSchema RequireField(DataSchema schema, string fieldName, string stepName)
        {
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                if (string.Equals(schema.Fields[index].Name, fieldName, StringComparison.Ordinal))
                {
                    return schema.Fields[index];
                }
            }

            throw new TransformationException("Step '" + stepName + "' names field '" + fieldName + "', which is not in the schema '" + schema.Name + "'.");
        }

        public static FieldSchema? FindField(DataSchema schema, string fieldName)
        {
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                if (string.Equals(schema.Fields[index].Name, fieldName, StringComparison.Ordinal))
                {
                    return schema.Fields[index];
                }
            }

            return null;
        }

        public static object ReadTyped(JsonNode node, FieldSchema field, int rowIndex, string stepName)
        {
            JsonValueKind kind = node.GetValueKind();
            switch (field.Type)
            {
                case FieldType.String:
                    return ReadString(node, kind, field, rowIndex, stepName);
                case FieldType.Integer:
                    return ReadInteger(node, kind, field, rowIndex, stepName);
                case FieldType.Decimal:
                    return ReadDecimal(node, kind, field, rowIndex, stepName);
                case FieldType.Boolean:
                    return ReadBoolean(kind, field, rowIndex, stepName);
                case FieldType.DateTimeUtc:
                    return ReadDateTime(node, kind, field, rowIndex, stepName);
                case FieldType.Binary:
                    return ReadBinary(node, kind, field, rowIndex, stepName);
                case FieldType.Json:
                    return node.ToJsonString();
                default:
                    throw new TransformationException("Field '" + field.Name + "' uses the unsupported field type " + field.Type + ".");
            }
        }

        private static object ReadString(JsonNode node, JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind != JsonValueKind.String)
            {
                throw TypeError(field, rowIndex, stepName, kind);
            }

            return node.GetValue<string>();
        }

        private static object ReadInteger(JsonNode node, JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind == JsonValueKind.Number)
            {
                string raw = node.ToJsonString();
                if (IsIntegerText(raw) && long.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value))
                {
                    return value;
                }
            }

            throw TypeError(field, rowIndex, stepName, kind);
        }

        private static object ReadDecimal(JsonNode node, JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind == JsonValueKind.Number && decimal.TryParse(node.ToJsonString(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out decimal value))
            {
                return value;
            }

            throw TypeError(field, rowIndex, stepName, kind);
        }

        private static object ReadBoolean(JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind == JsonValueKind.True)
            {
                return true;
            }

            if (kind == JsonValueKind.False)
            {
                return false;
            }

            throw TypeError(field, rowIndex, stepName, kind);
        }

        private static object ReadDateTime(JsonNode node, JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind == JsonValueKind.String)
            {
                return ParseUtcDateTime(node.GetValue<string>(), "field '" + field.Name + "' at row " + rowIndex + " in step '" + stepName + "'");
            }

            throw TypeError(field, rowIndex, stepName, kind);
        }

        private static object ReadBinary(JsonNode node, JsonValueKind kind, FieldSchema field, int rowIndex, string stepName)
        {
            if (kind != JsonValueKind.String)
            {
                throw TypeError(field, rowIndex, stepName, kind);
            }

            string base64 = node.GetValue<string>();
            try
            {
                Convert.FromBase64String(base64);
            }
            catch (FormatException ex)
            {
                LogMessage.Warning("ETL.TransformationValues.ReadBinary: the value of field '" + field.Name + "' in step '" + stepName + "' is not valid base64.", ex, ("step", stepName), ("field", field.Name), ("exceptionType", ex.GetType().Name));
                throw new TransformationException(InvalidDataPrefix + field.Name + "' at row " + rowIndex + " in step '" + stepName + "' is not valid base64.", ex);
            }

            return base64;
        }

        private static TransformationException TypeError(FieldSchema field, int rowIndex, string stepName, JsonValueKind kind)
        {
            return new TransformationException(InvalidDataPrefix + field.Name + "' at row " + rowIndex + " in step '" + stepName + "' has JSON kind " + kind + " but the schema declares " + field.Type + ".");
        }

        private static bool IsIntegerText(string raw)
        {
            return raw.IndexOf('.', StringComparison.Ordinal) < 0 && raw.IndexOf('e', StringComparison.Ordinal) < 0 && raw.IndexOf('E', StringComparison.Ordinal) < 0;
        }

        public static int CompareTyped(object left, object right, FieldType type)
        {
            if (type == FieldType.Integer)
            {
                return ((long)left).CompareTo((long)right);
            }

            if (type == FieldType.Decimal)
            {
                return ((decimal)left).CompareTo((decimal)right);
            }

            if (type == FieldType.Boolean)
            {
                return ((bool)left).CompareTo((bool)right);
            }

            if (type == FieldType.DateTimeUtc)
            {
                return ((DateTimeOffset)left).UtcDateTime.CompareTo(((DateTimeOffset)right).UtcDateTime);
            }

            return string.CompareOrdinal((string)left, (string)right);
        }

        public static JsonNode NodeFromTyped(object value, FieldType type)
        {
            if (type == FieldType.Integer)
            {
                return JsonValue.Create((long)value);
            }

            if (type == FieldType.Decimal)
            {
                return JsonValue.Create((decimal)value);
            }

            if (type == FieldType.Boolean)
            {
                return JsonValue.Create((bool)value);
            }

            if (type == FieldType.DateTimeUtc)
            {
                return JsonValue.Create(FormatUtc((DateTimeOffset)value));
            }

            return JsonValue.Create((string)value);
        }

        public static DateTimeOffset ParseUtcDateTime(string text, string context)
        {
            int timeSeparator = text.IndexOf('T', StringComparison.Ordinal);
            if (timeSeparator < 0)
            {
                throw new TransformationException("The date-time value of " + context + " must be ISO 8601 with a time part and an explicit UTC offset.");
            }

            string afterTime = text.Substring(timeSeparator + 1);
            bool hasOffset = afterTime.EndsWith("Z", StringComparison.OrdinalIgnoreCase)
                || afterTime.IndexOf('+', StringComparison.Ordinal) >= 0
                || afterTime.IndexOf('-', StringComparison.Ordinal) >= 0;
            if (!hasOffset)
            {
                throw new TransformationException("The date-time value of " + context + " must include an explicit UTC offset or 'Z'.");
            }

            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset parsed))
            {
                throw new TransformationException("The date-time value of " + context + " is not a valid ISO 8601 date-time with an offset.");
            }

            return parsed.ToUniversalTime();
        }

        public static string FormatUtc(DateTimeOffset value)
        {
            return value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
        }

        public static string? BuildLookupKey(JsonObject row, IReadOnlyList<string> fields)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < fields.Count; index++)
            {
                JsonNode? node;
                if (!row.TryGetPropertyValue(fields[index], out node))
                {
                    return null;
                }

                if (node == null)
                {
                    return null;
                }

                string text = node.ToJsonString();
                builder.Append(text.Length.ToString(CultureInfo.InvariantCulture));
                builder.Append(':');
                builder.Append(text);
                builder.Append(';');
            }

            return builder.ToString();
        }

        public static string BuildDistinctKey(JsonObject row, IReadOnlyList<string> fields)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < fields.Count; index++)
            {
                JsonNode? node;
                if (!row.TryGetPropertyValue(fields[index], out node))
                {
                    builder.Append("M;");
                    continue;
                }

                if (node == null)
                {
                    builder.Append("N;");
                    continue;
                }

                string text = node.ToJsonString();
                builder.Append('V');
                builder.Append(text.Length.ToString(CultureInfo.InvariantCulture));
                builder.Append(':');
                builder.Append(text);
                builder.Append(';');
            }

            return builder.ToString();
        }

        public static string KeyHash(string key)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        }

        public static string? CanonicalScalarText(JsonNode? node)
        {
            if (node == null)
            {
                return null;
            }

            JsonValueKind kind = node.GetValueKind();
            if (kind == JsonValueKind.String)
            {
                return node.GetValue<string>();
            }

            if (kind == JsonValueKind.Number)
            {
                return node.ToJsonString();
            }

            if (kind == JsonValueKind.True)
            {
                return "true";
            }

            if (kind == JsonValueKind.False)
            {
                return "false";
            }

            return node.ToJsonString();
        }

        public static JsonNode CastNode(JsonNode value, FieldType targetType, int? targetScale)
        {
            switch (targetType)
            {
                case FieldType.String:
                    return CastToString(value);
                case FieldType.Integer:
                    return CastToInteger(value);
                case FieldType.Decimal:
                    return CastToDecimal(value, targetScale);
                case FieldType.Boolean:
                    return CastToBoolean(value);
                case FieldType.DateTimeUtc:
                    return CastToDateTime(value);
                case FieldType.Binary:
                    return CastToBinary(value);
                case FieldType.Json:
                    return value.DeepClone();
                default:
                    throw new TransformationException(CastToPrefix + "the unsupported field type " + targetType + " failed.");
            }
        }

        private static JsonNode CastToString(JsonNode value)
        {
            JsonValueKind kind = value.GetValueKind();
            if (kind == JsonValueKind.String)
            {
                return JsonValue.Create(value.GetValue<string>());
            }

            if (kind == JsonValueKind.Number)
            {
                return JsonValue.Create(value.ToJsonString());
            }

            if (kind == JsonValueKind.True || kind == JsonValueKind.False)
            {
                return JsonValue.Create(kind == JsonValueKind.True ? "true" : "false");
            }

            throw CastFailure(kind, FieldType.String);
        }

        private static JsonNode CastToInteger(JsonNode value)
        {
            JsonValueKind kind = value.GetValueKind();
            if (kind == JsonValueKind.Number)
            {
                string raw = value.ToJsonString();
                if (IsIntegerText(raw) && long.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long parsed))
                {
                    return JsonValue.Create(parsed);
                }

                throw CastFailure(kind, FieldType.Integer);
            }

            if (kind == JsonValueKind.String && long.TryParse(value.GetValue<string>(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long fromText))
            {
                return JsonValue.Create(fromText);
            }

            throw CastFailure(kind, FieldType.Integer);
        }

        private static JsonNode CastToDecimal(JsonNode value, int? targetScale)
        {
            JsonValueKind kind = value.GetValueKind();
            bool parsed = false;
            decimal decimalValue = 0m;
            if (kind == JsonValueKind.Number)
            {
                parsed = decimal.TryParse(value.ToJsonString(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out decimalValue);
            }
            else if (kind == JsonValueKind.String)
            {
                parsed = decimal.TryParse(value.GetValue<string>(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimalValue);
            }

            if (!parsed)
            {
                throw CastFailure(kind, FieldType.Decimal);
            }

            return JsonValue.Create(ApplyDecimalScale(decimalValue, targetScale));
        }

        private static JsonNode CastToBoolean(JsonNode value)
        {
            JsonValueKind kind = value.GetValueKind();
            if (kind == JsonValueKind.True)
            {
                return JsonValue.Create(true);
            }

            if (kind == JsonValueKind.False)
            {
                return JsonValue.Create(false);
            }

            if (kind == JsonValueKind.String)
            {
                string text = value.GetValue<string>();
                if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase))
                {
                    return JsonValue.Create(true);
                }

                if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
                {
                    return JsonValue.Create(false);
                }
            }

            throw CastFailure(kind, FieldType.Boolean);
        }

        private static JsonNode CastToDateTime(JsonNode value)
        {
            if (value.GetValueKind() == JsonValueKind.String)
            {
                DateTimeOffset parsed = ParseUtcDateTime(value.GetValue<string>(), "cast to DateTimeUtc");
                return JsonValue.Create(FormatUtc(parsed));
            }

            throw CastFailure(value.GetValueKind(), FieldType.DateTimeUtc);
        }

        private static JsonNode CastToBinary(JsonNode value)
        {
            if (value.GetValueKind() != JsonValueKind.String)
            {
                throw CastFailure(value.GetValueKind(), FieldType.Binary);
            }

            string base64 = value.GetValue<string>();
            try
            {
                Convert.FromBase64String(base64);
            }
            catch (FormatException ex)
            {
                LogMessage.Warning("ETL.TransformationValues.CastToBinary: cast to Binary failed because the value is not valid base64.", ex, ("exceptionType", ex.GetType().Name));
                throw new TransformationException(CastToPrefix + "Binary failed: the value is not valid base64.", ex);
            }

            return JsonValue.Create(base64);
        }

        private static TransformationException CastFailure(JsonValueKind kind, FieldType targetType)
        {
            return new TransformationException(CastToPrefix + targetType + " from JSON kind " + kind + " cannot be done without loss.");
        }

        public static decimal ApplyDecimalScale(decimal value, int? scale)
        {
            if (scale == null || scale.Value < 0 || scale.Value > 28)
            {
                throw new TransformationException("A Decimal cast requires a scale from 0 to 28.");
            }

            if (value.Scale > scale.Value)
            {
                decimal rounded = decimal.Round(value, scale.Value, MidpointRounding.ToEven);
                if (rounded != value)
                {
                    throw new TransformationException("Cast to Decimal cannot be done without loss: the value has more fractional digits than scale " + scale.Value + ".");
                }
            }

            string formatted = value.ToString("F" + scale.Value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            return decimal.Parse(formatted, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        public static void ValidateDefaultValue(JsonNode defaultValue, FieldSchema field, string stepName)
        {
            JsonValueKind kind = defaultValue.GetValueKind();
            if (kind == JsonValueKind.Null)
            {
                if (field.Required)
                {
                    throw new TransformationException("Step '" + stepName + "' declares a null default for required field '" + field.Name + "'.");
                }

                return;
            }

            ReadTyped(defaultValue, field, 0, stepName);
        }

        public static object? LenientFactValue(JsonNode? node, FieldSchema field)
        {
            if (node == null)
            {
                return null;
            }

            JsonValueKind kind = node.GetValueKind();
            if (kind == JsonValueKind.String)
            {
                return StringFactValue(node, field);
            }

            if (kind == JsonValueKind.Number)
            {
                return NumberFactValue(node);
            }

            return ScalarFactValue(node, kind);
        }

        private static object StringFactValue(JsonNode node, FieldSchema field)
        {
            string text = node.GetValue<string>();
            if (field.Type == FieldType.DateTimeUtc && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset parsed))
            {
                return parsed;
            }

            return text;
        }

        private static object NumberFactValue(JsonNode node)
        {
            string raw = node.ToJsonString();
            if (IsIntegerText(raw) && long.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long integer))
            {
                return integer;
            }

            if (decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out decimal decimalValue))
            {
                return decimalValue;
            }

            return raw;
        }

        private static object ScalarFactValue(JsonNode node, JsonValueKind kind)
        {
            if (kind == JsonValueKind.True)
            {
                return true;
            }

            if (kind == JsonValueKind.False)
            {
                return false;
            }

            return node.ToJsonString();
        }

        public static object ConditionValue(JsonNode value, FieldSchema field, string stepName)
        {
            return ReadTyped(value, field, 0, stepName);
        }
    }

    /// <summary>DataMapper converter that performs the explicit typed cast of a Cast step.</summary>
    internal sealed class TransformationCastConverter : IValueConverter
    {
        private readonly int? targetScale;
        private readonly FieldType targetType;
        private readonly string fieldName;
        private readonly string stepName;

        public TransformationCastConverter(FieldType targetType, int? targetScale, string fieldName, string stepName)
        {
            this.targetType = targetType;
            this.targetScale = targetScale;
            this.fieldName = fieldName;
            this.stepName = stepName;
        }

        public string Name
        {
            get { return "cast-to-" + targetType; }
        }

        public ConversionResult Convert(JsonNode? value)
        {
            if (value == null)
            {
                return ConversionResult.Success(null);
            }

            try
            {
                return ConversionResult.Success(TransformationValues.CastNode(value, targetType, targetScale));
            }
            catch (TransformationException ex)
            {
                LogMessage.Warning("ETL.TransformationCastConverter: casting field '" + fieldName + "' in step '" + stepName + "' failed.", ex, ("step", stepName), ("field", fieldName), ("exceptionType", ex.GetType().Name));
                return ConversionResult.Failure(ex.Message);
            }
        }
    }

    /// <summary>A compiled filter condition that evaluates a RulesEngine rule against typed row facts.</summary>
    internal sealed class CompiledCondition
    {
        private int nextId;
        private readonly Rule rule;
        private readonly DataSchema schema;

        private CompiledCondition(DataSchema schema, Rule rule)
        {
            this.schema = schema;
            this.rule = rule;
        }

        public static CompiledCondition Compile(ConditionSpec spec, DataSchema schema, string stepName)
        {
            CompiledCondition compiler = new CompiledCondition(schema, new Rule("condition", new NullCheck("placeholder", "placeholder")));
            RuleExpression expression = compiler.CompileNode(spec, stepName);
            return new CompiledCondition(schema, new Rule("condition", expression));
        }

        public RuleResult Evaluate(JsonObject row)
        {
            Dictionary<string, object?> facts = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                FieldSchema field = schema.Fields[index];
                JsonNode? node;
                if (!row.TryGetPropertyValue(field.Name, out node))
                {
                    continue;
                }

                facts[field.Name] = TransformationValues.LenientFactValue(node, field);
            }

            return RuleEvaluator.Evaluate(rule, new FactSet(facts));
        }

        private RuleExpression CompileNode(ConditionSpec spec, string stepName)
        {
            nextId++;
            string id = "e" + nextId.ToString(CultureInfo.InvariantCulture);
            switch (spec.Kind)
            {
                case ConditionNodeKind.Comparison:
                    return CompileComparison(spec, id, stepName);
                case ConditionNodeKind.NullCheck:
                    TransformationValues.RequireField(schema, spec.FactField!, stepName);
                    return new NullCheck(id, spec.FactField!);
                case ConditionNodeKind.Not:
                    return new Not(id, CompileNode(spec.Children![0], stepName));
                case ConditionNodeKind.All:
                    return new AllOf(id, CompileChildren(spec, stepName));
                case ConditionNodeKind.Any:
                    return new AnyOf(id, CompileChildren(spec, stepName));
                default:
                    throw new TransformationException("Step '" + stepName + "' has an unsupported condition node kind " + spec.Kind + ".");
            }
        }

        private IReadOnlyList<RuleExpression> CompileChildren(ConditionSpec spec, string stepName)
        {
            List<RuleExpression> children = new List<RuleExpression>();
            for (int index = 0; index < spec.Children!.Count; index++)
            {
                children.Add(CompileNode(spec.Children[index], stepName));
            }

            return children;
        }

        private RuleExpression CompileComparison(ConditionSpec spec, string id, string stepName)
        {
            FieldSchema field = TransformationValues.RequireField(schema, spec.FactField!, stepName);
            if (spec.Value == null)
            {
                throw new TransformationException("Step '" + stepName + "' comparison on field '" + field.Name + "' has no value.");
            }

            object value = TransformationValues.ConditionValue(spec.Value, field, stepName);
            return new Comparison(id, field.Name, spec.Operator!.Value, value);
        }
    }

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

    internal sealed class RowSequenceOrderComparer : IComparer<RowSequence>
    {
        public static readonly RowSequenceOrderComparer Instance = new RowSequenceOrderComparer();

        public int Compare(RowSequence? x, RowSequence? y)
        {
            if (x == null || y == null)
            {
                throw new ArgumentException("Sequence entries must not be null.");
            }

            return x.Sequence.CompareTo(y.Sequence);
        }
    }
}

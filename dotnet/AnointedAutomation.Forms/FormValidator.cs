// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// Validates a JSON submission against a form schema and returns every failure.
    /// </summary>
    public static class FormValidator
    {
        /// <summary>
        /// Validates a submission against a schema.
        /// </summary>
        /// <param name="schema">The form schema.</param>
        /// <param name="submission">The submitted JSON object.</param>
        /// <returns>The validation result, with errors ordered by schema field order then unknown fields in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="schema"/> or <paramref name="submission"/> is null.</exception>
        public static FormValidationResult Validate(FormSchema schema, JsonObject submission)
        {
            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }

            if (submission == null)
            {
                throw new ArgumentNullException(nameof(submission));
            }

            List<FieldError> errors = new List<FieldError>();
            HashSet<string> knownPaths = BuildKnownPaths(schema);

            foreach (FormField field in schema.Fields)
            {
                ValidateField(submission, field, errors);
            }

            foreach (string leafPath in LeafPaths(submission, string.Empty))
            {
                if (!knownPaths.Contains(leafPath))
                {
                    errors.Add(new FieldError(leafPath, FormErrorCodes.UnknownField));
                }
            }

            return new FormValidationResult(errors.Count == 0, errors);
        }

        private static void ValidateField(JsonObject submission, FormField field, List<FieldError> errors)
        {
            JsonNode? node = Resolve(submission, field.Id);

            if (node == null || node.GetValueKind() == JsonValueKind.Null)
            {
                if (field.Required)
                {
                    errors.Add(new FieldError(field.Id, FormErrorCodes.Required));
                }

                return;
            }

            switch (field.Kind)
            {
                case FieldKind.Text:
                    ValidateText(field, node, errors);
                    break;
                case FieldKind.Number:
                    ValidateNumber(field, node, errors);
                    break;
                case FieldKind.Boolean:
                    ValidateBoolean(field, node, errors);
                    break;
                case FieldKind.Date:
                    ValidateDate(field, node, errors);
                    break;
                case FieldKind.Choice:
                    ValidateChoice(field, node, errors);
                    break;
            }
        }

        private static void ValidateText(FormField field, JsonNode node, List<FieldError> errors)
        {
            if (node.GetValueKind() != JsonValueKind.String)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
                return;
            }

            string text = node.GetValue<string>()!;
            int length = TextElementLength(text);

            if (field.MinLength.HasValue && length < field.MinLength.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.TooShort));
            }

            if (field.MaxLength.HasValue && length > field.MaxLength.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.TooLong));
            }
        }

        private static void ValidateNumber(FormField field, JsonNode node, List<FieldError> errors)
        {
            if (node.GetValueKind() != JsonValueKind.Number)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
                return;
            }

            if (!TryReadDecimal(node, out decimal value))
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
                return;
            }

            if (field.Min.HasValue && value < field.Min.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.BelowMin));
            }

            if (field.Max.HasValue && value > field.Max.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.AboveMax));
            }
        }

        private static void ValidateBoolean(FormField field, JsonNode node, List<FieldError> errors)
        {
            JsonValueKind kind = node.GetValueKind();

            if (kind != JsonValueKind.True && kind != JsonValueKind.False)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
            }
        }

        private static void ValidateDate(FormField field, JsonNode node, List<FieldError> errors)
        {
            if (node.GetValueKind() != JsonValueKind.String)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
                return;
            }

            string text = node.GetValue<string>()!;

            if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.InvalidDate));
                return;
            }

            if (field.MinDate.HasValue && date < field.MinDate.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.BelowMin));
            }

            if (field.MaxDate.HasValue && date > field.MaxDate.Value)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.AboveMax));
            }
        }

        private static void ValidateChoice(FormField field, JsonNode node, List<FieldError> errors)
        {
            if (node.GetValueKind() != JsonValueKind.String)
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.Type));
                return;
            }

            string value = node.GetValue<string>()!;
            IReadOnlyList<string>? choices = field.Choices;

            if (choices == null || !choices.Contains(value, StringComparer.Ordinal))
            {
                errors.Add(new FieldError(field.Id, FormErrorCodes.InvalidChoice));
            }
        }

        private static bool TryReadDecimal(JsonNode node, out decimal value)
        {
            JsonValue jsonValue = node.AsValue();
            if (jsonValue.TryGetValue(out value))
            {
                return true;
            }

            if (jsonValue.TryGetValue(out JsonElement element))
            {
                return element.TryGetDecimal(out value);
            }

            return decimal.TryParse(
                jsonValue.ToJsonString(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value);
        }

        private static int TextElementLength(string text)
        {
            int length = 0;
            TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);
            while (enumerator.MoveNext())
            {
                length++;
            }

            return length;
        }

        private static JsonNode? Resolve(JsonObject submission, string id)
        {
            JsonNode? current = submission;

            foreach (string segment in id.Split('.'))
            {
                if (current == null || current.GetValueKind() != JsonValueKind.Object)
                {
                    return null;
                }

                JsonObject obj = current.AsObject();
                if (!obj.TryGetPropertyValue(segment, out current))
                {
                    return null;
                }
            }

            return current;
        }

        private static HashSet<string> BuildKnownPaths(FormSchema schema)
        {
            HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);

            foreach (FormField field in schema.Fields)
            {
                known.Add(field.Id);

                int index = field.Id.IndexOf('.');
                while (index >= 0)
                {
                    known.Add(field.Id.Substring(0, index));
                    index = field.Id.IndexOf('.', index + 1);
                }
            }

            return known;
        }

        private static IEnumerable<string> LeafPaths(JsonObject obj, string prefix)
        {
            foreach (KeyValuePair<string, JsonNode?> property in obj)
            {
                string path = prefix.Length == 0 ? property.Key : prefix + "." + property.Key;
                JsonNode? node = property.Value;

                if (node != null && node.GetValueKind() == JsonValueKind.Object)
                {
                    JsonObject child = node.AsObject();
                    foreach (string sub in LeafPaths(child, path))
                    {
                        yield return sub;
                    }
                }
                else
                {
                    yield return path;
                }
            }
        }
    }
}

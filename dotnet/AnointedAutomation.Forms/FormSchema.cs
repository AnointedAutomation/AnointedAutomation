// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

using static AnointedAutomation.Utility.Forms.FieldMessages;

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// A form schema: an id and an ordered list of fields.
    /// </summary>
    public sealed class FormSchema
    {

        private FormSchema(string formId, IReadOnlyList<FormField> fields)
        {
            FormId = formId;
            Fields = fields;
        }

        /// <summary>
        /// The fields, in creation order.
        /// </summary>
        public IReadOnlyList<FormField> Fields { get; }
        /// <summary>
        /// The form id.
        /// </summary>
        public string FormId { get; }

        /// <summary>
        /// Creates a schema, rejecting every invalid definition at once.
        /// </summary>
        /// <param name="formId">The form id.</param>
        /// <param name="fields">The fields.</param>
        /// <returns>A validated schema.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="formId"/> or <paramref name="fields"/> is null.</exception>
        /// <exception cref="FormSchemaException">The field definitions have one or more problems.</exception>
        public static FormSchema Create(string formId, IEnumerable<FormField> fields)
        {
            if (formId == null)
            {
                throw new ArgumentNullException(nameof(formId));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            List<FormField> fieldList = new List<FormField>();
            foreach (FormField field in fields)
            {
                if (field == null)
                {
                    throw new ArgumentException("A field is null.", nameof(fields));
                }

                fieldList.Add(field);
            }

            List<string> problems = new List<string>();

            ValidateIds(fieldList, problems);
            ValidateConstraints(fieldList, problems);

            if (problems.Count > 0)
            {
                throw new FormSchemaException(
                    "The form schema has " + problems.Count + " problem" + (problems.Count == 1 ? "" : "s") + ".",
                    problems);
            }

            return new FormSchema(formId, fieldList);
        }

        private static bool IsParentPath(string parent, string child)
        {
            return child.StartsWith(parent + ".", StringComparison.Ordinal);
        }

        private static void ValidateChoiceConstraints(FormField field, List<string> problems)
        {
            IReadOnlyList<string>? choices = field.Choices;

            if (choices == null || choices.Count == 0)
            {
                problems.Add(FieldPrefix + field.Id + "' has an empty choice list.");
                return;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> duplicates = choices.Where(choice => !seen.Add(choice)).ToList();
            if (duplicates.Count > 0)
            {
                problems.Add(FieldPrefix + field.Id + "' has duplicate choice '" + duplicates[0] + "'.");
            }
        }

        private static void ValidateConstraints(List<FormField> fields, List<string> problems)
        {
            foreach (FormField field in fields)
            {
                ValidateFieldConstraints(field, problems);
            }
        }

        private static void ValidateDateConstraints(FormField field, List<string> problems)
        {
            if (field.MinDate.HasValue && field.MaxDate.HasValue && field.MinDate.Value > field.MaxDate.Value)
            {
                problems.Add(FieldPrefix + field.Id + "' has min above max.");
            }
        }

        private static void ValidateFieldConstraints(FormField field, List<string> problems)
        {
            switch (field.Kind)
            {
                case FieldKind.Text:
                    ValidateTextConstraints(field, problems);
                    break;
                case FieldKind.Number:
                    ValidateNumberConstraints(field, problems);
                    break;
                case FieldKind.Date:
                    ValidateDateConstraints(field, problems);
                    break;
                case FieldKind.Choice:
                    ValidateChoiceConstraints(field, problems);
                    break;
            }
        }

        private static void ValidateIds(List<FormField> fields, List<string> problems)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                string id = fields[i].Id;

                if (string.IsNullOrWhiteSpace(id))
                {
                    problems.Add("Field at index " + i + " has a blank id.");
                    continue;
                }

                string[] segments = id.Split('.');
                for (int s = 0; s < segments.Length; s++)
                {
                    if (segments[s].Length == 0)
                    {
                        problems.Add("Field id '" + id + "' has an empty segment.");
                        break;
                    }
                }

                for (int j = i + 1; j < fields.Count; j++)
                {
                    string other = fields[j].Id;

                    if (string.Equals(id, other, StringComparison.Ordinal))
                    {
                        problems.Add("Duplicate field id '" + id + "'.");
                    }
                    else if (IsParentPath(id, other))
                    {
                        problems.Add(FieldPrefix + id + "' is a parent path of field id '" + other + "'.");
                    }
                    else if (IsParentPath(other, id))
                    {
                        problems.Add(FieldPrefix + other + "' is a parent path of field id '" + id + "'.");
                    }
                }
            }
        }

        private static void ValidateNumberConstraints(FormField field, List<string> problems)
        {
            if (field.Min.HasValue && field.Max.HasValue && field.Min.Value > field.Max.Value)
            {
                problems.Add(FieldPrefix + field.Id + "' has min above max.");
            }
        }

        private static void ValidateTextConstraints(FormField field, List<string> problems)
        {
            if (field.MinLength.HasValue && field.MinLength.Value < 0)
            {
                problems.Add(FieldPrefix + field.Id + "' has a negative minLength.");
            }

            if (field.MaxLength.HasValue && field.MaxLength.Value < 0)
            {
                problems.Add(FieldPrefix + field.Id + "' has a negative maxLength.");
            }

            if (field.MinLength.HasValue && field.MaxLength.HasValue && field.MinLength.Value > field.MaxLength.Value)
            {
                problems.Add(FieldPrefix + field.Id + "' has minLength above maxLength.");
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// A funder report template: an id, a name and its fields in the order the funder form asks for them. The type is
    /// immutable, and it refuses a duplicate field id at the moment it is made, so the mapper always has one place to
    /// put each field's text.
    /// </summary>
    public sealed class ReportTemplate
    {
        private readonly List<ReportField> _fields;

        /// <summary>Creates a template.</summary>
        /// <param name="id">The template's id, for example <c>example-trust-2026</c>. Not blank.</param>
        /// <param name="name">The template's name, for example <c>Example Trust general fund</c>. Not blank.</param>
        /// <param name="fields">The fields, in form order. At least one, and no id twice.</param>
        /// <exception cref="ArgumentNullException">The id, the name or the field list is null.</exception>
        /// <exception cref="ArgumentException">The id or the name is blank, the field list is empty or holds a null, or two fields share an id.</exception>
        public ReportTemplate(string id, string name, IReadOnlyList<ReportField> fields)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A report template needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A report template needs a name.", nameof(name));
            }
            if (fields.Count == 0)
            {
                throw new ArgumentException("A report template needs at least one field.", nameof(fields));
            }
            List<string> ids = new List<string>();
            for (int i = 0; i < fields.Count; i++)
            {
                ReportField field = fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A field list holds no null.", nameof(fields));
                }
                for (int k = 0; k < ids.Count; k++)
                {
                    if (string.Equals(ids[k], field.Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            "The field id '" + field.Id + "' appears twice in the template.",
                            nameof(fields));
                    }
                }
                ids.Add(field.Id);
            }
            Id = id;
            Name = name;
            _fields = new List<ReportField>(fields);
        }

        /// <summary>The template's id.</summary>
        public string Id { get; }

        /// <summary>The template's name.</summary>
        public string Name { get; }

        /// <summary>The fields, in form order.</summary>
        public IReadOnlyList<ReportField> Fields { get { return _fields.AsReadOnly(); } }
    }
}

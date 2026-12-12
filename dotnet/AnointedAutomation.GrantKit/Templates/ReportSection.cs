// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>A named part of a funder report, with its fields in form order. Immutable.</summary>
    public sealed class ReportSection
    {
        private readonly List<ReportField> _fields;

        /// <summary>Creates a section.</summary>
        /// <param name="id">The section id, unique in its template. Not blank.</param>
        /// <param name="title">The section title, as the funder form writes it. Not blank.</param>
        /// <param name="fields">The fields, in form order. At least one, and none null.</param>
        /// <exception cref="ArgumentNullException">The id, the title or the field list is null.</exception>
        /// <exception cref="ArgumentException">A name is blank, the field list is empty or holds a null, or a field
        /// belongs to another section.</exception>
        public ReportSection(string id, string title, IReadOnlyList<ReportField> fields)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (title == null)
            {
                throw new ArgumentNullException(nameof(title));
            }
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A report section needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A report section needs a title.", nameof(title));
            }
            if (fields.Count == 0)
            {
                throw new ArgumentException("A report section needs at least one field.", nameof(fields));
            }
            for (int i = 0; i < fields.Count; i++)
            {
                ReportField field = fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A field list holds no null.", nameof(fields));
                }
                if (!string.Equals(field.SectionId, id, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "The field '" + field.Id + "' belongs to the section '" + field.SectionId
                        + "', not to '" + id + "'.",
                        nameof(fields));
                }
            }
            Id = id;
            Title = title;
            _fields = new List<ReportField>(fields);
        }

        /// <summary>The section id.</summary>
        public string Id { get; }

        /// <summary>The section title.</summary>
        public string Title { get; }

        /// <summary>The fields, in form order.</summary>
        public IReadOnlyList<ReportField> Fields { get { return _fields.AsReadOnly(); } }
    }
}

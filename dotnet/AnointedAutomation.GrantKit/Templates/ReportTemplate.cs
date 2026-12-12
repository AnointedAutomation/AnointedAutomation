// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// A funder report template: an id, a name and its sections in the order the funder form asks for them. The type is
    /// immutable, and it refuses a duplicate section or field id at the moment it is made, so the mapper always has one
    /// place to put each field's text.
    /// </summary>
    public sealed class ReportTemplate
    {
        private readonly List<ReportSection> _sections;
        private readonly List<ReportField> _fields;

        /// <summary>Creates a template.</summary>
        /// <param name="id">The template's id, for example <c>example-trust-2026</c>. Not blank.</param>
        /// <param name="name">The template's name, for example <c>Example Trust general fund</c>. Not blank.</param>
        /// <param name="sections">The sections, in form order. At least one, and no section or field id twice.</param>
        /// <exception cref="ArgumentNullException">The id, the name or the section list is null.</exception>
        /// <exception cref="ArgumentException">The id or the name is blank, the section list is empty or holds a null,
        /// or two sections or fields share an id.</exception>
        public ReportTemplate(string id, string name, IReadOnlyList<ReportSection> sections)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            if (sections == null)
            {
                throw new ArgumentNullException(nameof(sections));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A report template needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A report template needs a name.", nameof(name));
            }
            if (sections.Count == 0)
            {
                throw new ArgumentException("A report template needs at least one section.", nameof(sections));
            }
            _sections = new List<ReportSection>(sections);
            _fields = new List<ReportField>();
            for (int i = 0; i < _sections.Count; i++)
            {
                ReportSection section = _sections[i];
                if (section == null)
                {
                    throw new ArgumentException("A section list holds no null.", nameof(sections));
                }
                for (int k = 0; k < i; k++)
                {
                    if (string.Equals(_sections[k].Id, section.Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            "The section id '" + section.Id + "' appears twice in the template.",
                            nameof(sections));
                    }
                }
                for (int f = 0; f < section.Fields.Count; f++)
                {
                    ReportField field = section.Fields[f];
                    for (int k = 0; k < _fields.Count; k++)
                    {
                        if (string.Equals(_fields[k].Id, field.Id, StringComparison.Ordinal))
                        {
                            throw new ArgumentException(
                                "The field id '" + field.Id + "' appears twice in the template.",
                                nameof(sections));
                        }
                    }
                    _fields.Add(field);
                }
            }
            Id = id;
            Name = name;
        }

        /// <summary>The template's id.</summary>
        public string Id { get; }

        /// <summary>The template's name.</summary>
        public string Name { get; }

        /// <summary>The sections, in form order.</summary>
        public IReadOnlyList<ReportSection> Sections { get { return _sections.AsReadOnly(); } }

        /// <summary>Every field, in section order and then form order.</summary>
        public IReadOnlyList<ReportField> Fields { get { return _fields.AsReadOnly(); } }
    }
}

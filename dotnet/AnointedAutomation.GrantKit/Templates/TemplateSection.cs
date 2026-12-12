// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// One named section of a funder report template, with at least one field.
    /// </summary>
    public sealed class TemplateSection
    {
        /// <summary>Creates a template section.</summary>
        /// <param name="Id">The stable section id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Title">The funder's section title. Not blank.</param>
        /// <param name="Fields">The fields of the section, at least one.</param>
        /// <exception cref="ArgumentException">An id, title or field rule is broken.</exception>
        public TemplateSection(string Id, string Title, IReadOnlyList<TemplateField> Fields)
        {
            if (Id == null)
            {
                throw new ArgumentNullException(nameof(Id));
            }
            if (!IdRules.IsValid(Id))
            {
                throw new ArgumentException(
                    "Template section id '" + Id + "' must match " + IdRules.Pattern + ".",
                    nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Title))
            {
                throw new ArgumentException("A template section needs a title.", nameof(Title));
            }
            if (Fields == null)
            {
                throw new ArgumentNullException(nameof(Fields));
            }
            if (Fields.Count == 0)
            {
                throw new ArgumentException("A template section needs at least one field.", nameof(Fields));
            }

            List<TemplateField> copy = new List<TemplateField>(Fields.Count);
            for (int i = 0; i < Fields.Count; i++)
            {
                TemplateField field = Fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A template field must not be null.", nameof(Fields));
                }
                copy.Add(field);
            }

            this.Id = Id;
            this.Title = Title;
            this.Fields = copy.AsReadOnly();
        }

        /// <summary>The stable section id.</summary>
        public string Id { get; }

        /// <summary>The funder's section title.</summary>
        public string Title { get; }

        /// <summary>The fields of the section.</summary>
        public IReadOnlyList<TemplateField> Fields { get; }
    }
}

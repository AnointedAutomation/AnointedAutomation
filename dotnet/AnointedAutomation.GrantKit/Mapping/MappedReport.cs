// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The result of one mapping run: a row per template field, in template order, and every finding the run
    /// reported. A missing field and an over-limit field are normal outcomes, never exceptions.
    /// </summary>
    public sealed class MappedReport
    {
        /// <summary>Creates a mapped report.</summary>
        /// <param name="TemplateId">The template the report was made from, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Fields">The mapped fields. Not null, with one id at most.</param>
        /// <param name="Findings">The findings of the run, in the order the run reported them. Not null.</param>
        /// <exception cref="ArgumentException">An id is invalid, a field or finding is null, or a field id repeats.</exception>
        public MappedReport(string TemplateId, IReadOnlyList<MappedField> Fields, IReadOnlyList<MappingFinding> Findings)
        {
            if (TemplateId == null)
            {
                throw new ArgumentNullException(nameof(TemplateId));
            }
            if (!IdRules.IsValid(TemplateId))
            {
                throw new ArgumentException(
                    "Mapped report template id '" + TemplateId + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (Fields == null)
            {
                throw new ArgumentNullException(nameof(Fields));
            }
            if (Findings == null)
            {
                throw new ArgumentNullException(nameof(Findings));
            }

            List<MappedField> fieldCopy = new List<MappedField>(Fields.Count);
            HashSet<string> fieldIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Fields.Count; i++)
            {
                MappedField field = Fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A mapped field must not be null.", nameof(Fields));
                }
                if (!fieldIds.Add(field.Id))
                {
                    throw new ArgumentException(
                        "Mapped field id '" + field.Id + "' appears more than once.", nameof(Fields));
                }
                fieldCopy.Add(field);
            }

            List<MappingFinding> findingCopy = new List<MappingFinding>(Findings.Count);
            for (int i = 0; i < Findings.Count; i++)
            {
                MappingFinding finding = Findings[i];
                if (finding == null)
                {
                    throw new ArgumentException("A finding must not be null.", nameof(Findings));
                }
                findingCopy.Add(finding);
            }

            this.TemplateId = TemplateId;
            this.Fields = fieldCopy.AsReadOnly();
            this.Findings = findingCopy.AsReadOnly();
        }

        /// <summary>The template the report was made from.</summary>
        public string TemplateId { get; }

        /// <summary>The mapped fields, in template order.</summary>
        public IReadOnlyList<MappedField> Fields { get; }

        /// <summary>The findings of the run, in the order the run reported them.</summary>
        public IReadOnlyList<MappingFinding> Findings { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// The values an organization fills in for its AI-use policy: who it is for, when it takes effect, who owns it,
    /// which tools are approved, which data classes may go into a prompt and which never do, how often the policy is
    /// reviewed, who handles a mistake and which categories the guard masks. Every value is required and checked, so a
    /// draft never goes out with a guessed name, a guessed date or an undecided data class.
    /// </summary>
    public sealed class PolicyOptions
    {
        private readonly List<string> _approvedTools;
        private readonly List<DataClass> _dataClasses;
        private readonly List<string> _guardedCategories;

        /// <summary>Creates the options.</summary>
        /// <param name="organizationName">The organization the policy is for. Not null or blank.</param>
        /// <param name="effectiveDate">The date the policy takes effect. The caller supplies it, so no clock is read.</param>
        /// <param name="ownerRole">The role that owns the policy and reviews it. Not null or blank.</param>
        /// <param name="approvedTools">The AI tools the organization approves. Not null; at least one; no blank entry.</param>
        /// <param name="dataClasses">The data classes and their rules. Not null; at least one; at least one forbidden; no undecided rule; no repeated name.</param>
        /// <param name="reviewIntervalMonths">How many months between reviews, 1 to 36.</param>
        /// <param name="contactRole">The role a person writes to or tells when something goes wrong. Not null or blank.</param>
        /// <param name="guardedCategories">The categories the guard masks automatically. Not null; may be empty; no blank entry.</param>
        /// <exception cref="ArgumentException">
        /// A role or the organization name is blank, a list is null, the approved tools are empty, a data class is null,
        /// has an unknown rule or repeats a name, no data class is forbidden, the review interval is outside 1 to 36
        /// months, or a list entry is blank.
        /// </exception>
#pragma warning disable S107 // The public constructor shape is fixed by existing callers; parameters cannot be merged.
        public PolicyOptions(
            string organizationName,
            DateOnly effectiveDate,
            string ownerRole,
            IReadOnlyList<string> approvedTools,
            IReadOnlyList<DataClass> dataClasses,
            int reviewIntervalMonths,
            string contactRole,
            IReadOnlyList<string> guardedCategories)
        {
            RequireText(organizationName, "A policy needs the organization name.", nameof(organizationName));
            RequireText(ownerRole, "A policy needs the role that owns it.", nameof(ownerRole));
            RequireText(contactRole, "A policy needs the role to contact when something goes wrong.", nameof(contactRole));
            RequireList(approvedTools, "A policy needs the approved tools list.", nameof(approvedTools));
            if (approvedTools.Count == 0)
            {
                throw new ArgumentException("A policy needs at least one approved tool.", nameof(approvedTools));
            }
            RequireList(dataClasses, "A policy needs the data classes list.", nameof(dataClasses));
            if (dataClasses.Count == 0)
            {
                throw new ArgumentException("A policy needs at least one data class.", nameof(dataClasses));
            }
            if (reviewIntervalMonths < 1 || reviewIntervalMonths > 36)
            {
                throw new ArgumentException("A review interval is 1 to 36 months.", nameof(reviewIntervalMonths));
            }
            RequireList(guardedCategories, "A policy needs the guarded categories list; use an empty one for none.", nameof(guardedCategories));

            OrganizationName = organizationName;
            this.effectiveDate = effectiveDate;
            OwnerRole = ownerRole;
            _approvedTools = CopyStrings(approvedTools, nameof(approvedTools));
            _dataClasses = CopyClasses(dataClasses, nameof(dataClasses));
            this.reviewIntervalMonths = reviewIntervalMonths;
            ContactRole = contactRole;
            _guardedCategories = CopyStrings(guardedCategories, nameof(guardedCategories));
        }
#pragma warning restore S107

        /// <summary>The AI tools the organization approves, in the order the caller gave them.</summary>
        public IReadOnlyList<string> ApprovedTools { get { return _approvedTools.AsReadOnly(); } }

        /// <summary>The role a person writes to or tells when something goes wrong.</summary>
        public string ContactRole { get; }

        /// <summary>The data classes and their rules, in the order the caller gave them.</summary>
        public IReadOnlyList<DataClass> DataClasses { get { return _dataClasses.AsReadOnly(); } }

        /// <summary>The date the policy takes effect.</summary>
        public DateOnly effectiveDate { get; }

        /// <summary>The categories the guard masks automatically, in the order the caller gave them.</summary>
        public IReadOnlyList<string> GuardedCategories { get { return _guardedCategories.AsReadOnly(); } }

        /// <summary>The organization the policy is for.</summary>
        public string OrganizationName { get; }

        /// <summary>The role that owns the policy and reviews it.</summary>
        public string OwnerRole { get; }

        /// <summary>How many months between reviews, 1 to 36.</summary>
        public int reviewIntervalMonths { get; }

        /// <summary>Copies the data classes and checks every rule the policy states for them.</summary>
        /// <param name="values">The data classes to copy.</param>
        /// <param name="parameterName">The parameter name to report on failure.</param>
        /// <returns>The copied list.</returns>
        /// <exception cref="ArgumentException">A class is null, has an unknown rule, repeats a name, or no class is forbidden.</exception>
        private static List<DataClass> CopyClasses(IReadOnlyList<DataClass> values, string parameterName)
        {
            List<DataClass> copy = new List<DataClass>(values.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool forbidden = false;
            for (int i = 0; i < values.Count; i++)
            {
                DataClass item = values[i];
                if (item == null)
                {
                    throw new ArgumentException("A data class entry is null.", parameterName);
                }
                if (item.Rule == DataClassRule.Unknown)
                {
                    throw new ArgumentException(
                        "The data class '" + item.Name + "' has no rule; give it Allowed or Forbidden.",
                        parameterName);
                }
                if (!names.Add(item.Name))
                {
                    throw new ArgumentException(
                        "The data class name '" + item.Name + "' repeats; each name is listed once.",
                        parameterName);
                }

                if (item.Rule == DataClassRule.Forbidden)
                {
                    forbidden = true;
                }

                copy.Add(item);
            }

            if (!forbidden)
            {
                throw new ArgumentException("A policy needs at least one forbidden data class.", parameterName);
            }

            return copy;
        }

        /// <summary>Copies a list of names, rejecting a blank entry.</summary>
        /// <param name="values">The list to copy.</param>
        /// <param name="parameterName">The parameter the list came from.</param>
        /// <returns>The copied list, with each entry trimmed.</returns>
        /// <exception cref="ArgumentException">An entry is blank.</exception>
        private static List<string> CopyStrings(IReadOnlyList<string> values, string parameterName)
        {
            List<string> copy = new List<string>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(values[i]))
                {
                    throw new ArgumentException("A list entry is blank.", parameterName);
                }

                copy.Add(values[i].Trim());
            }

            return copy;
        }

        /// <summary>Requires the list to be present.</summary>
        /// <typeparam name="T">The entry type.</typeparam>
        /// <param name="values">The list to check.</param>
        /// <param name="message">The message when the list is null.</param>
        /// <param name="parameterName">The parameter name to report.</param>
        /// <exception cref="ArgumentException"><paramref name="values"/> is null.</exception>
        private static void RequireList<T>(IReadOnlyList<T>? values, string message, string parameterName)
        {
            if (values == null)
            {
                throw new ArgumentException(message, parameterName);
            }
        }

        /// <summary>Requires the text to be non-blank.</summary>
        /// <param name="value">The text to check.</param>
        /// <param name="message">The message when the text is blank.</param>
        /// <param name="parameterName">The parameter name to report.</param>
        /// <exception cref="ArgumentException"><paramref name="value"/> is blank.</exception>
        private static void RequireText(string value, string message, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, parameterName);
            }
        }
    }
}

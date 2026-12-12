// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// The values the organization fills in for its AI-use policy: who it covers, who owns it, when it takes effect,
    /// how often it is reviewed, which tools are approved and which data is never allowed in a prompt. Every value is
    /// required and checked, so no policy goes out with a guessed name or date.
    /// </summary>
    public sealed class AiUsePolicyOptions
    {
        private readonly List<string> _approvedTools;
        private readonly List<string> _prohibitedData;

        /// <summary>Creates the options.</summary>
        /// <param name="organizationName">The organization the policy is for. Not null or blank.</param>
        /// <param name="policyOwner">The person or role that owns the policy and takes a report of a problem. Not null or blank.</param>
        /// <param name="contactEmail">The address a person writes to when something goes wrong. Not null or blank.</param>
        /// <param name="effectiveDate">The date the policy takes effect. Written as an ISO date.</param>
        /// <param name="reviewMonths">How many months between reviews, 1 to 60.</param>
        /// <param name="approvedTools">The AI tools the organization approves. Not null; may be empty; no entry may be blank.</param>
        /// <param name="prohibitedData">Extra data the organization never puts in a prompt. Not null; may be empty; no entry may be blank.</param>
        /// <exception cref="ArgumentException">
        /// A string is blank, the review period is outside 1 to 60 months, a list is null, or a list entry is blank.
        /// </exception>
        public AiUsePolicyOptions(
            string organizationName,
            string policyOwner,
            string contactEmail,
            DateOnly effectiveDate,
            int reviewMonths,
            IReadOnlyList<string> approvedTools,
            IReadOnlyList<string> prohibitedData)
        {
            if (string.IsNullOrWhiteSpace(organizationName))
            {
                throw new ArgumentException("A policy needs the organization name.", nameof(organizationName));
            }
            if (string.IsNullOrWhiteSpace(policyOwner))
            {
                throw new ArgumentException("A policy needs its owner.", nameof(policyOwner));
            }
            if (string.IsNullOrWhiteSpace(contactEmail))
            {
                throw new ArgumentException("A policy needs the contact address for a problem.", nameof(contactEmail));
            }
            if (reviewMonths < 1 || reviewMonths > 60)
            {
                throw new ArgumentException("A review period is 1 to 60 months.", nameof(reviewMonths));
            }
            if (approvedTools == null)
            {
                throw new ArgumentException("A policy needs the approved tools list; use an empty one for none.", nameof(approvedTools));
            }
            if (prohibitedData == null)
            {
                throw new ArgumentException("A policy needs the prohibited data list; use an empty one for none.", nameof(prohibitedData));
            }

            OrganizationName = organizationName;
            PolicyOwner = policyOwner;
            ContactEmail = contactEmail;
            this.effectiveDate = effectiveDate;
            this.reviewMonths = reviewMonths;
            _approvedTools = Copy(approvedTools, nameof(approvedTools));
            _prohibitedData = Copy(prohibitedData, nameof(prohibitedData));
        }

        /// <summary>The organization the policy is for.</summary>
        public string OrganizationName { get; }

        /// <summary>The person or role that owns the policy.</summary>
        public string PolicyOwner { get; }

        /// <summary>The address a person writes to when something goes wrong.</summary>
        public string ContactEmail { get; }

        /// <summary>The date the policy takes effect.</summary>
        public DateOnly effectiveDate { get; }

        /// <summary>How many months between reviews.</summary>
        public int reviewMonths { get; }

        /// <summary>The AI tools the organization approves.</summary>
        public IReadOnlyList<string> ApprovedTools { get { return _approvedTools.AsReadOnly(); } }

        /// <summary>Extra data the organization never puts in a prompt.</summary>
        public IReadOnlyList<string> ProhibitedData { get { return _prohibitedData.AsReadOnly(); } }

        /// <summary>Copies a list, rejecting a blank entry.</summary>
        /// <param name="values">The list to copy.</param>
        /// <param name="parameterName">The parameter the list came from.</param>
        /// <returns>The copied list.</returns>
        /// <exception cref="ArgumentException">An entry is blank.</exception>
        private static List<string> Copy(IReadOnlyList<string> values, string parameterName)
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
    }
}

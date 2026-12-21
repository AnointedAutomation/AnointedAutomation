// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// Donors the resolver treats as one statement recipient: a stable id, the primary donor and every member with the
    /// reason it was joined. The primary donor is the ordinal-smallest donor id in the household.
    /// </summary>
    public sealed class Household
    {
        private readonly IReadOnlyList<HouseholdMember> _members;

        /// <summary>Creates a household.</summary>
        /// <param name="id">The household id: the primary donor's explicit household id, or <c>hh-</c> and the primary id.</param>
        /// <param name="primary">The primary donor, the ordinal-smallest donor id in the household.</param>
        /// <param name="members">Every member, sorted by donor id. The list is copied.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The id is missing, or the member list is empty.</exception>
        public Household(string id, Donor primary, IReadOnlyList<HouseholdMember> members)
        {
            if (primary == null)
            {
                throw new ArgumentNullException(nameof(primary));
            }
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Household id is required.", nameof(id));
            }
            if (members.Count == 0)
            {
                throw new ArgumentException("A household needs at least one member.", nameof(members));
            }

            Id = id;
            Primary = primary;
            _members = new List<HouseholdMember>(members).AsReadOnly();
        }

        /// <summary>The household id: the primary donor's explicit household id, or <c>hh-</c> and the primary id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>Every member, sorted by donor id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<HouseholdMember> Members { get { return _members; } }

        /// <summary>The primary donor, the ordinal-smallest donor id in the household.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public Donor Primary { get; }
    }
}

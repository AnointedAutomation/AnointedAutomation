// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The person or household a gift is acknowledged to: an id from the caller's own system, the names printed on the
    /// acknowledgment, the postal address, the email addresses and the optional household grouping.
    /// </summary>
    public sealed class Donor
    {
        private readonly IReadOnlyList<string> _emails;

        /// <summary>Creates a donor.</summary>
        /// <param name="id">The caller's stable donor id. Not null or empty.</param>
        /// <param name="displayName">The name printed on the acknowledgment (a joint gift uses both names).</param>
        /// <param name="familyName">The family name, used by later rules to match household members.</param>
        /// <param name="address">The donor's postal address.</param>
        /// <param name="emails">Email addresses, in the order they should be tried. The list is copied.</param>
        /// <param name="householdId">The caller's household id, when the donor belongs to one.</param>
        /// <exception cref="ArgumentException">The id is missing, or the display name is missing.</exception>
        public Donor(string id, string displayName, string familyName, PostalAddress address, IReadOnlyList<string> emails, string? householdId)
        {
            Id = id;
            DisplayName = displayName;
            FamilyName = familyName;
            Address = address;
            _emails = new List<string>(emails).AsReadOnly();
            HouseholdId = householdId;
            ModelValidator.Validate(this);
        }

        /// <summary>The donor's postal address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public PostalAddress Address { get; }

        /// <summary>The name printed on the acknowledgment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string DisplayName { get; }

        /// <summary>Email addresses, in the order they should be tried.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> Emails { get { return _emails; } }

        /// <summary>The family name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string FamilyName { get; }

        /// <summary>The caller's household id, when the donor belongs to one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? HouseholdId { get; }

        /// <summary>The caller's stable donor id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }
    }
}

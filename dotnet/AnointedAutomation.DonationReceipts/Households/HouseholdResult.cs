// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// What <see cref="HouseholdResolver.Resolve"/> found: the households in primary donor order and the findings staff
    /// should review, such as a merge by shared email.
    /// </summary>
    public sealed class HouseholdResult
    {
        private readonly IReadOnlyList<ReceiptFinding> _findings;
        private readonly IReadOnlyList<Household> _households;

        /// <summary>Creates a household result.</summary>
        /// <param name="households">The households, sorted by primary donor id. The list is copied.</param>
        /// <param name="findings">The findings, in stable order. The list is copied.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HouseholdResult(IReadOnlyList<Household> households, IReadOnlyList<ReceiptFinding> findings)
        {
            if (households == null)
            {
                throw new ArgumentNullException(nameof(households));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            _households = new List<Household>(households).AsReadOnly();
            _findings = new List<ReceiptFinding>(findings).AsReadOnly();
        }

        /// <summary>The findings, in stable order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>The households, sorted by primary donor id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<Household> Households { get { return _households; } }
    }
}

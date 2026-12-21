// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The charity that issues the acknowledgment: its legal name, employer identification number (EIN) and postal
    /// address, plus the optional signer and the religious-organization flag IRS Publication 1771 refers to.
    /// </summary>
    public sealed class Organization
    {
        /// <summary>Creates an organization.</summary>
        /// <param name="legalName">The legal name printed on the acknowledgment. Not null or empty.</param>
        /// <param name="ein">Employer identification number in <c>NN-NNNNNNN</c> form.</param>
        /// <param name="address">The organization's postal address.</param>
        /// <param name="isReligiousOrg">True for a church or other religious organization.</param>
        /// <param name="signerName">Name of the person who signs the acknowledgment, when there is one.</param>
        /// <param name="signerTitle">Title of the person who signs the acknowledgment, when there is one.</param>
        /// <exception cref="ArgumentException">The legal name is missing, or the EIN is not <c>NN-NNNNNNN</c>.</exception>
        public Organization(string legalName, string ein, PostalAddress address, bool isReligiousOrg, string? signerName, string? signerTitle)
        {
            LegalName = legalName;
            Ein = ein;
            Address = address;
            IsReligiousOrg = isReligiousOrg;
            SignerName = signerName;
            SignerTitle = signerTitle;
            ModelValidator.Validate(this);
        }

        /// <summary>The organization's postal address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public PostalAddress Address { get; }

        /// <summary>Employer identification number in <c>NN-NNNNNNN</c> form.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Ein { get; }

        /// <summary>True for a church or other religious organization.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool IsReligiousOrg { get; }

        /// <summary>The legal name printed on the acknowledgment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string LegalName { get; }

        /// <summary>Name of the person who signs the acknowledgment, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? SignerName { get; }

        /// <summary>Title of the person who signs the acknowledgment, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? SignerTitle { get; }
    }
}

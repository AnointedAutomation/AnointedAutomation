// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// The organization facts a grant application asks for again and again, named the way the public Candid
    /// organization data names them so a profile can be filled from data the organization already has. The kit never
    /// calls Candid: the profile arrives as a file or an object. Candid publishes no national common application form;
    /// it publishes the organization data it can prepopulate into an application.
    /// </summary>
    public sealed class OrganizationProfile
    {
        /// <summary>Creates a profile.</summary>
        /// <param name="Name">The legal organization name. Not blank.</param>
        /// <param name="ein">The nine digit employer identification number, such as <c>12-3456789</c>, or null.</param>
        /// <param name="Mission">The mission statement, or null.</param>
        /// <param name="Website">The web address, or null.</param>
        /// <param name="Phone">The phone number, or null.</param>
        /// <param name="Email">The general email address, or null.</param>
        /// <param name="AddressLine">The street address, or null.</param>
        /// <param name="City">The city, or null.</param>
        /// <param name="State">The state or province, or null.</param>
        /// <param name="PostalCode">The postal code, or null.</param>
        /// <param name="Country">The country, or null.</param>
        /// <param name="ContactName">The person a funder writes to, or null.</param>
        /// <param name="ContactEmail">The email of that person, or null.</param>
        /// <param name="NteeCode">The National Taxonomy of Exempt Entities code, or null.</param>
        /// <param name="Subsection">The tax subsection, such as <c>501(c)(3)</c>, or null.</param>
        /// <param name="foundingYear">The year the organization was founded, or null.</param>
        /// <param name="rulingYear">The year the tax exemption was ruled, or null.</param>
        /// <exception cref="ArgumentException"><paramref name="Name"/> is blank.</exception>
        public OrganizationProfile(
            string Name,
            string? ein,
            string? Mission,
            string? Website,
            string? Phone,
            string? Email,
            string? AddressLine,
            string? City,
            string? State,
            string? PostalCode,
            string? Country,
            string? ContactName,
            string? ContactEmail,
            string? NteeCode,
            string? Subsection,
            int? foundingYear,
            int? rulingYear)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("An organization profile needs a name.", nameof(Name));
            }

            this.Name = Name;
            this.ein = ein;
            this.Mission = Mission;
            this.Website = Website;
            this.Phone = Phone;
            this.Email = Email;
            this.AddressLine = AddressLine;
            this.City = City;
            this.State = State;
            this.PostalCode = PostalCode;
            this.Country = Country;
            this.ContactName = ContactName;
            this.ContactEmail = ContactEmail;
            this.NteeCode = NteeCode;
            this.Subsection = Subsection;
            this.foundingYear = foundingYear;
            this.rulingYear = rulingYear;
        }

        /// <summary>The legal organization name.</summary>
        public string Name { get; }

        /// <summary>The nine digit employer identification number, or null.</summary>
        public string? ein { get; }

        /// <summary>The mission statement, or null.</summary>
        public string? Mission { get; }

        /// <summary>The web address, or null.</summary>
        public string? Website { get; }

        /// <summary>The phone number, or null.</summary>
        public string? Phone { get; }

        /// <summary>The general email address, or null.</summary>
        public string? Email { get; }

        /// <summary>The street address, or null.</summary>
        public string? AddressLine { get; }

        /// <summary>The city, or null.</summary>
        public string? City { get; }

        /// <summary>The state or province, or null.</summary>
        public string? State { get; }

        /// <summary>The postal code, or null.</summary>
        public string? PostalCode { get; }

        /// <summary>The country, or null.</summary>
        public string? Country { get; }

        /// <summary>The person a funder writes to, or null.</summary>
        public string? ContactName { get; }

        /// <summary>The email of that person, or null.</summary>
        public string? ContactEmail { get; }

        /// <summary>The National Taxonomy of Exempt Entities code, or null.</summary>
        public string? NteeCode { get; }

        /// <summary>The tax subsection, or null.</summary>
        public string? Subsection { get; }

        /// <summary>The year the organization was founded, or null.</summary>
        public int? foundingYear { get; }

        /// <summary>The year the tax exemption was ruled, or null.</summary>
        public int? rulingYear { get; }
    }
}

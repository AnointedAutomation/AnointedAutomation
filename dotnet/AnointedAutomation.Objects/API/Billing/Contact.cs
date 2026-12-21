// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System;
using System.Runtime.Serialization;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents contact information for a person including name and contact details.
    /// </summary>
    [System.Serializable]
    public class Contact
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Contact"/> class.
        /// </summary>
        public Contact()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Contact"/> class with specified properties.
        /// </summary>
        /// <param name="dob">Date of birth (defaults to 1900-01-01 if not specified).</param>
        /// <param name="firstName">The person's first name (required).</param>
        /// <param name="lastName">The person's last name (required).</param>
        /// <param name="middleName">The person's middle name (optional).</param>
        /// <param name="number">The person's phone number.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="firstName"/> or <paramref name="lastName"/> is null or empty. No blank name is
        /// substituted.
        /// </exception>
        public Contact(System.DateTime dob, string firstName, string lastName, string middleName, ulong number)
        {
            ArgumentException.ThrowIfNullOrEmpty(firstName);
            ArgumentException.ThrowIfNullOrEmpty(lastName);

            this.dob = dob != default ? dob : new System.DateTime(1900, 1, 1, 0, 0, 0, System.DateTimeKind.Unspecified);
            this.FirstName = firstName;
            this.LastName = lastName;
            this.MiddleName = middleName;
            this.number = number;
        }

        /// <summary>
        /// Gets or sets the person's date of birth.
        /// </summary>
        [DataMember]
        public System.DateTime dob
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the person's first name.
        /// </summary>
        [DataMember]
        public string? FirstName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the person's last name.
        /// </summary>
        [DataMember]
        public string? LastName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the person's middle name.
        /// </summary>
        [DataMember]
        public string? MiddleName
        {
            get; set;
        }

        /// <summary>
        /// This is their phone number if they have one
        /// </summary>
        [DataMember]
        public ulong number
        {
            get; set;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields
using AnointedAutomation.Objects.Billing;
using Newtonsoft.Json.Linq;

namespace AnointedAutomation.Objects.Account
{
    /// <summary>
    /// Represents a user profile with additional account settings, inheriting basic contact information.
    /// </summary>
    public class Profile : Contact
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Profile"/> class.
        /// </summary>
        public Profile()
        { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Profile"/> class with specified properties.
        /// </summary>
        /// <param name="accountSetting">JSON object containing user account settings.</param>
        /// <param name="dob">Date of birth.</param>
        /// <param name="firstName">First name.</param>
        /// <param name="lastName">Last name.</param>
        /// <param name="middleName">Middle name.</param>
        /// <param name="number">Contact number.</param>
        public Profile(
            JObject accountSetting,
            System.DateTime dob,
            string firstName,
            string lastName,
            string middleName,
            ulong number
        )
            : base(dob, firstName, lastName, middleName, number)
        {
            this.AccountSettings = accountSetting;
        }

        /// <summary>
        /// Gets or sets the JSON object containing user account settings.
        /// </summary>
        public JObject? AccountSettings { get; set; }
    }
}

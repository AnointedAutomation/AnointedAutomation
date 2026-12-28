// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents payee information for payment processing.
    /// </summary>
    public class PayeeInfo
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PayeeInfo"/> class.
        /// </summary>
        public PayeeInfo()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PayeeInfo"/> class with specified properties.
        /// </summary>
        /// <param name="clientId">The client identifier.</param>
        /// <param name="email">The payee's email address.</param>
        /// <param name="merchantId">The merchant identifier.</param>
        public PayeeInfo(string clientId, string email, string merchantId)
        {
            ClientId = clientId;
            Email = email;
            MerchantId = merchantId;
        }

        /// <summary>
        /// Gets or sets the client identifier.
        /// </summary>
        [DataMember(Name = "client_id")]
        public string? ClientId { get; set; }

        /// <summary>
        /// Gets or sets the payee's email address.
        /// </summary>
        [DataMember(Name = "email_address")]
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the merchant identifier.
        /// </summary>
        [DataMember(Name = "merchant_id")]
        public string? MerchantId { get; set; }
    }
}

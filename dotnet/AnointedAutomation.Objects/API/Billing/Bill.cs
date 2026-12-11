// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a billing record containing payment information, purchase history, and subscriptions.
    /// </summary>
    public class Bill
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Bill"/> class.
        /// </summary>
        public Bill()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Bill"/> class with specified properties.
        /// </summary>
        /// <param name="userId">The user's unique identifier.</param>
        /// <param name="addressBilling">The billing address.</param>
        /// <param name="orders">List of order IDs.</param>
        /// <param name="paymentTypes">Payment methods on file.</param>
        /// <param name="purchases">List of purchases made.</param>
        /// <param name="refunds">List of refunded purchases.</param>
        /// <param name="subscriptions">List of active subscriptions.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="addressBilling"/>, <paramref name="orders"/>, <paramref name="paymentTypes"/>,
        /// <paramref name="purchases"/>, <paramref name="refunds"/> or <paramref name="subscriptions"/> is null. No
        /// blank object is substituted.
        /// </exception>
        public Bill(string userId, Address addressBilling, List<string> orders, PaymentCredentials paymentTypes, List<Purchase> purchases, List<Purchase> refunds, List<Subscription> subscriptions)
        {
            ArgumentNullException.ThrowIfNull(addressBilling);
            ArgumentNullException.ThrowIfNull(orders);
            ArgumentNullException.ThrowIfNull(paymentTypes);
            ArgumentNullException.ThrowIfNull(purchases);
            ArgumentNullException.ThrowIfNull(refunds);
            ArgumentNullException.ThrowIfNull(subscriptions);

            this._id = userId;
            this.AdressBilling = addressBilling;
            this.Orders = orders;
            this.PaymentTypesOnFile = paymentTypes;
            this.Purchases = purchases;
            this.Refunds = refunds;
            this.Subscriptions = subscriptions;
        }

        /// <summary>
        /// Gets or sets the unique identifier for the billing record (user ID).
        /// </summary>
        [DataMember]
        public string? _id { get; set; }

        /// <summary>
        /// Keep a billign address on file
        /// </summary>
        [DataMember]
        public Address? AdressBilling
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the list of order IDs associated with this billing record.
        /// </summary>
        [DataMember]
        public List<string>? Orders
        {
            get; set;
        }

        /// <summary>
        /// Credit cards, billing, etc
        /// </summary>
        [DataMember]
        public PaymentCredentials? PaymentTypesOnFile
        {
            get; set;
        }

        /// <summary>
        /// All purchases made
        /// </summary>
        [DataMember]
        public List<Purchase>? Purchases
        {
            get; set;
        }

        /// <summary>
        /// Purchases that have been refunded
        /// </summary>
        [DataMember]
        public List<Purchase>? Refunds
        {
            get; set;
        }

        /// <summary>
        /// Subscriptions
        /// </summary>
        [DataMember]
        public List<Subscription>? Subscriptions
        {
            get; set;
        }

        /// <summary>
        /// Gets the primary payment method on file (credit card or payee info).
        /// </summary>
        /// <returns>The primary payment method, or null if none exists.</returns>
        public dynamic? GetPrimaryPayment()
        {
            if (PaymentTypesOnFile == null)
            {
                return null;
            }

            if (PaymentTypesOnFile.CreditCard != null)
            {
                return PaymentTypesOnFile.CreditCard;
            }
            else if (PaymentTypesOnFile.PayeeInfo != null)
            {
                return PaymentTypesOnFile.PayeeInfo;
            }
            else
                return null;
        }
    }
}

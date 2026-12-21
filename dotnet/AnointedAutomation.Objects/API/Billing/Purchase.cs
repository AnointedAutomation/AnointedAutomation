// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Collections.Generic;
using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a purchase transaction with billing, shipping, and payment details.
    /// Includes status history tracking for audit purposes.
    /// </summary>
    [System.Serializable]
    public class Purchase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Purchase"/> class.
        /// Automatically generates a new transaction ID.
        /// </summary>
        public Purchase()
        {
            this.TransactionId = System.Guid.NewGuid().ToString();
            this.StatusHistory = new List<StatusHistoryEntry>();
            this.OrderStatus = TransactionStatus.Pending;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Purchase"/> class with specified properties.
        /// </summary>
        /// <param name="billing">The billing address (required).</param>
        /// <param name="shipping">The shipping address (defaults to billing address if null).</param>
        /// <param name="company">The company the purchase is from (required).</param>
        /// <param name="discount">The flat discount amount.</param>
        /// <param name="discountPerc">The discount percentage.</param>
        /// <param name="donation">The donation amount.</param>
        /// <param name="isRefund">Whether this is a refund transaction.</param>
        /// <param name="item">The purchased product (required).</param>
        /// <param name="paymentType">The type of payment used.</param>
        /// <param name="purchaser">The person making the purchase (required).</param>
        /// <param name="taxLocation">The tax jurisdiction.</param>
        /// <param name="taxPercentage">The tax rate percentage.</param>
        /// <param name="time">The time of purchase (defaults to current time).</param>
        /// <param name="tip">The tip amount.</param>
        /// <exception cref="System.ArgumentNullException">Thrown when required parameters are null.</exception>
        public Purchase(Address billing, Address shipping, string company, decimal discount, decimal discountPerc, decimal donation, bool isRefund, Product item,
            PaymentType paymentType, Contact purchaser, string taxLocation, decimal taxPercentage, System.DateTime time, decimal tip)
        {
            AddressBilling = billing ?? throw new System.ArgumentNullException(nameof(billing));
            // No shipping address is a legitimate call (see the constructor's doc): the order ships to the billing
            // address, which is a stated rule and not an invented address.
            AddressShipping = billing;
            if (shipping != null)
            {
                AddressShipping = shipping;
            }
            this.Company = company ?? throw new System.ArgumentNullException(nameof(company));
            this.discount = discount;
            this.discountPerc = discountPerc <= 0 ? this.discountPerc = 1 : this.discountPerc = discountPerc;
            this.donation = donation;
            TransactionId = System.Guid.NewGuid().ToString();
            this.isRefund = isRefund;
            this.Item = item ?? throw new System.ArgumentNullException(nameof(item));
            this.paymentType = paymentType;
            this.Purchaser = purchaser ?? throw new System.ArgumentNullException(nameof(purchaser));
            this.TaxLocation = taxLocation;
            this.taxPercentage = taxPercentage <= 0 ? this.taxPercentage = 1 : this.taxPercentage = taxPercentage;
            decimal weightedPrice = (Item.cost + (this.Item.price * this.Item.quantitySold));
            this.taxAmount = weightedPrice * (this.taxPercentage / 100);
            this.time = time != default ? time : System.DateTime.Now;
            this.tip = tip;
            this.total = weightedPrice + this.taxAmount + this.tip + this.donation;
        }

        /// <summary>The billing address of the purchase, when one was given.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public Address? AddressBilling
        {
            get; set;
        }

        /// <summary>
        /// For all intents and purposes this is the recipient
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public Address? AddressShipping
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the company from which the purchase was made.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? Company
        {
            get; set;
        }

        /// <summary>
        /// Flat discount rate
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public decimal discount
        {
            get; set;
        }

        /// <summary>
        /// Percentage of a discount
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public decimal discountPerc
        {
            get; set;
        }

        /// <summary>The donation amount added to the purchase total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public decimal donation
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this purchase is a gift.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public bool isGift
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this purchase is a refund.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public bool isRefund
        {
            get; set;
        }

        /// <summary>
        /// This is the name of the object(s) or service(s) they just purchased
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public Product? Item
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the current order status.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [Newtonsoft.Json.JsonProperty(Order = 18)]
        [DataMember]
        public TransactionStatus OrderStatus
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the type of payment used for the purchase.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public PaymentType paymentType
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the contact information of the purchaser.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public Contact? Purchaser
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the status change history for audit purposes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [Newtonsoft.Json.JsonProperty(Order = 19)]
        [DataMember]
        public List<StatusHistoryEntry>? StatusHistory
        {
            get; set;
        }

        /// <summary>
        /// Amount of money that went to taxes
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public decimal taxAmount
        {
            get; set;
        }

        /// <summary>
        /// State/Province for tax purposes
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public string? TaxLocation
        {
            get; set;
        }

        /// <summary>
        /// Sale's tax percentage
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public decimal taxPercentage
        {
            get; set;
        }

        /// <summary>
        /// Time of purchase
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public System.DateTime time
        {
            get; set;
        }

        /// <summary>The tip amount added to the purchase total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public decimal tip
        {
            get; set;
        }

        /// <summary>
        /// Total amount after cost, taxes and possibly tip?, donation?
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [Newtonsoft.Json.JsonProperty(Order = 16)]
        [DataMember]
        public decimal total
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the unique identifier for this transaction.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [Newtonsoft.Json.JsonProperty(Order = 17)]
        [DataMember]
        public string TransactionId
        {
            get; set;
        }

        /// <summary>
        /// Updates the order status with history tracking.
        /// </summary>
        /// <param name="newStatus">The new status.</param>
        /// <param name="changedBy">Who made the change.</param>
        /// <param name="reason">The reason for the change.</param>
        public void UpdateOrderStatus(TransactionStatus newStatus, string changedBy, string reason)
        {
            TransactionStatus previousStatus = OrderStatus;
            OrderStatus = newStatus;

            if (StatusHistory == null)
            {
                StatusHistory = new List<StatusHistoryEntry>();
            }

            StatusHistory.Add(new StatusHistoryEntry(previousStatus.ToString(), newStatus.ToString(), changedBy, reason));
        }
    }
}

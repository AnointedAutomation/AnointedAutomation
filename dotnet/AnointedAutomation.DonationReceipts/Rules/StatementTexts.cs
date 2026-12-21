// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The statement texts a receipt can carry, in one table. The library hides no default: the caller passes a table
    /// in <see cref="Receipts.ReceiptOptions"/>, and <see cref="Pub1771"/> is the wording IRS Publication 1771 prints,
    /// which an organization can override in one place.
    /// </summary>
    public sealed class StatementTexts
    {
        private static readonly StatementTexts Pub1771Texts = new StatementTexts(
            "No goods or services were provided in exchange for this contribution.",
            "The only goods or services provided in exchange for this contribution were intangible religious benefits.",
            "In exchange for this contribution, the organization provided {description} with a good-faith estimated value of {value}.",
            "The amount of the contribution deductible for federal income tax purposes is limited to the excess of {payment} over the value of goods or services provided, {value}.");

        /// <summary>Creates the statement table.</summary>
        /// <param name="noGoodsOrServices">
        /// The statement for a gift that received nothing in return. IRS Publication 1771, "Written acknowledgment".
        /// </param>
        /// <param name="intangibleReligiousBenefits">
        /// The statement for a religious organization whose only return was intangible religious benefits. IRS
        /// Publication 1771, "Written acknowledgment".
        /// </param>
        /// <param name="goodsOrServicesProvided">
        /// The statement naming goods or services and their good-faith value; <c>{description}</c> and <c>{value}</c>
        /// are replaced. IRS Publication 1771, "Written acknowledgment".
        /// </param>
        /// <param name="quidProQuo">
        /// The quid pro quo disclosure; <c>{payment}</c> and <c>{value}</c> are replaced. IRS Publication 1771,
        /// "Quid pro quo contributions". Used by the quid pro quo rules, not by this release.
        /// </param>
        /// <exception cref="ArgumentNullException">A text is null.</exception>
        public StatementTexts(string noGoodsOrServices, string intangibleReligiousBenefits, string goodsOrServicesProvided, string quidProQuo)
        {
            if (noGoodsOrServices == null)
            {
                throw new ArgumentNullException(nameof(noGoodsOrServices));
            }
            if (intangibleReligiousBenefits == null)
            {
                throw new ArgumentNullException(nameof(intangibleReligiousBenefits));
            }
            if (goodsOrServicesProvided == null)
            {
                throw new ArgumentNullException(nameof(goodsOrServicesProvided));
            }
            if (quidProQuo == null)
            {
                throw new ArgumentNullException(nameof(quidProQuo));
            }
            NoGoodsOrServices = noGoodsOrServices;
            IntangibleReligiousBenefits = intangibleReligiousBenefits;
            GoodsOrServicesProvided = goodsOrServicesProvided;
            QuidProQuo = quidProQuo;
        }

        /// <summary>The goods-or-services statement, with <c>{description}</c> and <c>{value}</c> tokens.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string GoodsOrServicesProvided { get; }

        /// <summary>The statement used when a religious organization gave only intangible religious benefits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string IntangibleReligiousBenefits { get; }

        /// <summary>The statement for a gift that received nothing in return.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string NoGoodsOrServices { get; }

        /// <summary>The default table, quoted from IRS Publication 1771.</summary>
        public static StatementTexts Pub1771 { get { return Pub1771Texts; } }

        /// <summary>The quid pro quo disclosure, with <c>{payment}</c> and <c>{value}</c> tokens.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string QuidProQuo { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Receipts;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The per-gift decisions a written acknowledgment needs: which rule path applies, which acknowledgment level, the
    /// exact goods-or-services statement and how a non-cash gift is described. Both <see cref="Receipts.ReceiptBuilder"/>
    /// and <see cref="Statements.StatementBuilder"/> read them from here, so one gift is judged one way.
    /// </summary>
    internal static class ReceiptRules
    {
        /// <summary>Judges one gift against IRS Publication 1771 and Publication 526.</summary>
        /// <param name="organization">The charity that received the gift. Not null.</param>
        /// <param name="gift">The gift to judge. Not null.</param>
        /// <param name="texts">The statement table. Not null.</param>
        /// <returns>The path, level, statement and non-cash description of the gift.</returns>
        /// <exception cref="ArgumentException">A benefit that needs a value has none.</exception>
        internal static ReceiptRuleResult Evaluate(Organization organization, Gift gift, StatementTexts texts)
        {
            List<GiftBenefit> reportableBenefits = ReportableBenefits(organization, gift);
            ReceiptPath path = PathFor(gift, reportableBenefits);
            string statement = StatementFor(organization, gift, reportableBenefits, texts);
            string? nonCashDescription = gift.Kind == GiftKind.NonCash
                ? gift.NonCashCategory.ToString() + ": " + gift.Description
                : null;

            return new ReceiptRuleResult(path, AcknowledgmentPolicy.For(gift), statement, nonCashDescription);
        }

        /// <summary>Chooses the rule path: property, quid pro quo, or the standard no-benefits receipt.</summary>
        /// <param name="gift">The gift.</param>
        /// <param name="reportableBenefits">The benefits that must be reported.</param>
        /// <returns>The receipt path.</returns>
        private static ReceiptPath PathFor(Gift gift, List<GiftBenefit> reportableBenefits)
        {
            if (gift.Kind == GiftKind.NonCash)
            {
                return ReceiptPath.NonCash;
            }
            if (reportableBenefits.Count > 0)
            {
                return ReceiptPath.QuidProQuo;
            }
            return ReceiptPath.Standard;
        }

        /// <summary>
        /// The benefits that count as goods or services: substantial, and at a religious organization not an
        /// intangible religious benefit, which IRS Publication 1771 does not treat as goods or services.
        /// </summary>
        /// <param name="organization">The organization.</param>
        /// <param name="gift">The gift.</param>
        /// <returns>The benefits that must be reported.</returns>
        private static List<GiftBenefit> ReportableBenefits(Organization organization, Gift gift)
        {
            List<GiftBenefit> benefits = new List<GiftBenefit>();
            for (int i = 0; i < gift.Benefits.Count; i++)
            {
                GiftBenefit benefit = gift.Benefits[i];
                if (benefit.IsInsubstantial)
                {
                    continue;
                }
                // IRS Publication 1771, "Written acknowledgment": a religious organization may state that the only
                // goods or services were intangible religious benefits, so they never trigger the quid pro quo path.
                if (organization.IsReligiousOrg && benefit.IsIntangibleReligious)
                {
                    continue;
                }
                benefits.Add(benefit);
            }
            return benefits;
        }

        /// <summary>Chooses and fills the one statement the acknowledgment carries.</summary>
        /// <param name="organization">The organization.</param>
        /// <param name="gift">The gift.</param>
        /// <param name="reportableBenefits">The benefits that must be reported.</param>
        /// <param name="texts">The statement wording.</param>
        /// <returns>The statement for the acknowledgment.</returns>
        private static string StatementFor(Organization organization, Gift gift, List<GiftBenefit> reportableBenefits, StatementTexts texts)
        {
            // IRS Publication 1771, "Written acknowledgment": whenever the charity provided goods or services, the
            // acknowledgment describes them and gives a good-faith estimate of their value. The test is the benefits,
            // not the path: a non-cash gift that also came with goods or services owes the same statement, and it must
            // never claim that nothing was provided.
            if (reportableBenefits.Count > 0)
            {
                List<string> descriptions = new List<string>();
                long valueMinor = 0L;
                for (int i = 0; i < reportableBenefits.Count; i++)
                {
                    GiftBenefit benefit = reportableBenefits[i];
                    long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                    if (!fairMarketValueMinor.HasValue)
                    {
                        throw new ArgumentException("Gift " + gift.Id + " benefit '" + benefit.Description + "' needs fairMarketValueMinor.");
                    }
                    descriptions.Add(benefit.Description);
                    valueMinor += fairMarketValueMinor.Value;
                }
                return texts.GoodsOrServicesProvided
                    .Replace("{description}", string.Join(", ", descriptions))
                    .Replace("{value}", MoneyFormat.Usd(valueMinor));
            }

            if (organization.IsReligiousOrg && gift.Benefits.Count > 0)
            {
                bool areAllIntangibleReligious = true;
                for (int i = 0; i < gift.Benefits.Count; i++)
                {
                    if (!gift.Benefits[i].IsIntangibleReligious)
                    {
                        areAllIntangibleReligious = false;
                        break;
                    }
                }
                if (areAllIntangibleReligious)
                {
                    // IRS Publication 1771, "Written acknowledgment": only a religious organization may use this
                    // statement, and only when every benefit is intangible and religious.
                    return texts.IntangibleReligiousBenefits;
                }
            }

            // IRS Publication 1771, "Written acknowledgment": the acknowledgment states whether the charity provided
            // any goods or services, and this is the exact kind of statement for "none".
            return texts.NoGoodsOrServices;
        }
    }

    /// <summary>What the shared receipt rules decided for one gift.</summary>
    internal sealed class ReceiptRuleResult
    {
        /// <summary>Creates the result of the shared rules.</summary>
        /// <param name="path">Which rule path applies.</param>
        /// <param name="acknowledgment">Whether the IRS requires this acknowledgment.</param>
        /// <param name="statement">The exact goods-or-services statement.</param>
        /// <param name="nonCashDescription">The non-cash description, or null for a cash-type gift.</param>
        internal ReceiptRuleResult(ReceiptPath path, AcknowledgmentLevel acknowledgment, string statement, string? nonCashDescription)
        {
            Path = path;
            Acknowledgment = acknowledgment;
            Statement = statement;
            NonCashDescription = nonCashDescription;
        }

        /// <summary>Whether the IRS requires this acknowledgment.</summary>
        internal AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>The non-cash description, or null for a cash-type gift.</summary>
        internal string? NonCashDescription { get; }

        /// <summary>Which rule path applies.</summary>
        internal ReceiptPath Path { get; }

        /// <summary>The exact goods-or-services statement.</summary>
        internal string Statement { get; }
    }
}

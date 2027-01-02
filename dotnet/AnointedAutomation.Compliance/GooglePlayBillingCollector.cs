// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that digital goods use Google Play Billing and that no outside payment SDK is offered for them.
    /// </summary>
    internal sealed class GooglePlayBillingCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show Play Billing is used.
        /// </summary>
        private static readonly string[] BillingTokens =
        {
            "com.android.billingclient", "BillingClient", "billing-ktx"
        };

        /// <summary>
        /// The tokens that show digital goods are sold.
        /// </summary>
        private static readonly string[] DigitalGoodsTokens =
        {
            "subscription", "subscribe", "premium", "in-app", "consumable", "BillingClient", "com.android.billingclient"
        };

        /// <summary>
        /// The tokens that show an outside payment implementation.
        /// </summary>
        private static readonly string[] ExternalPaymentTokens =
        {
            "com.stripe", "StripeAPI", "STPAPIClient", "Braintree", "com.braintreepayments", "com.paypal", "PayPal", "Paddle"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GooglePlayBillingCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-PLAY-BILLING";

        /// <summary>
        /// Requires Play Billing for digital goods and fails when an outside payment SDK ships with them.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            bool billing = Scan.ContainsAny(BillingTokens);
            bool digital = billing || Scan.ContainsAny(DigitalGoodsTokens);
            bool external = Scan.ContainsAny(ExternalPaymentTokens);

            if (!digital)
            {
                NotApplicable(result, "No digital goods or payment path was detected.");
                return;
            }

            if (external)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app sells digital goods but ships an outside payment SDK.",
                    ExternalPaymentTokens[0]));
                return;
            }

            if (!billing)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.Medium,
                    "The app appears to sell digital goods but no Play Billing implementation was found.",
                    DigitalGoodsTokens[0]));
                return;
            }

            result.status = ControlStatus.Pass;
            ScannedFile? source = Scan.FirstFileContainingAny(BillingTokens);
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "build",
                Description = "Digital goods use Google Play Billing.",
                FilePath = source == null ? null : source.Path,
                line = source == null ? 0 : source.LineOfAny(BillingTokens)
            });
        }
    }
}

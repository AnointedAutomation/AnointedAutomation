// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that digital goods go through StoreKit and that no outside payment path is offered, as App Store Review
    /// Guideline 3.1.1 requires.
    /// </summary>
    internal sealed class AppleInAppPurchaseCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show digital goods are sold.
        /// </summary>
        private static readonly string[] DigitalGoodsTokens =
        {
            "subscription", "subscribe", "premium", "in-app purchase", "consumable", "non-consumable", "StoreKit"
        };

        /// <summary>
        /// The tokens that show an outside payment implementation.
        /// </summary>
        private static readonly string[] ExternalPaymentTokens =
        {
            "STPAPIClient", "com.stripe", "StripeAPI", "Braintree", "PayPal", "Paddle", "checkout.stripe.com", "buy.stripe.com"
        };

        /// <summary>
        /// The tokens that show an in-app purchase implementation.
        /// </summary>
        private static readonly string[] StoreKitTokens =
        {
            "StoreKit", "SKPaymentQueue", "SKProduct", "SKProductsRequest", "com.revenuecat"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleInAppPurchaseCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-IN-APP-PURCHASE";

        /// <summary>
        /// Requires StoreKit for digital goods and fails when an outside payment SDK ships with them.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            bool digital = Scan.ContainsAny(DigitalGoodsTokens);
            bool storeKit = Scan.ContainsAny(StoreKitTokens);
            bool external = Scan.ContainsAny(ExternalPaymentTokens);

            if (external && digital)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app sells digital goods but ships an outside payment SDK or checkout link.",
                    ExternalPaymentTokens[0]));
                return;
            }

            if (storeKit)
            {
                result.status = ControlStatus.Pass;
                ScannedFile? source = Scan.FirstFileContainingAny(StoreKitTokens);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "source",
                    Description = "Digital goods use in-app purchase.",
                    FilePath = source == null ? null : source.Path,
                    line = source == null ? 0 : source.LineOfAny(StoreKitTokens)
                });
                return;
            }

            if (digital)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.Medium,
                    "The app appears to sell digital goods but no in-app purchase implementation was found.",
                    DigitalGoodsTokens[0]));
                return;
            }

            NotApplicable(result, "No digital goods or payment path was detected.");
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that Sign in with Apple is offered whenever other third-party logins are, as App Store Review Guideline
    /// 4.8 requires.
    /// </summary>
    internal sealed class AppleSignInCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show Sign in with Apple is offered.
        /// </summary>
        private static readonly string[] AppleTokens =
        {
            "ASAuthorizationAppleIDProvider", "SignInWithAppleButton", "ASAuthorizationAppleIDButton", "ASAuthorizationController"
        };

        /// <summary>
        /// The tokens that show another third-party login is offered.
        /// </summary>
        private static readonly string[] SocialTokens =
        {
            "GoogleSignIn", "GIDSignIn", "FBSDKLogin", "FacebookLogin", "FacebookLoginButton",
            "Auth0", "MSAL", "Twitter", "LinkedIn"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleSignInCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-SIGN-IN-WITH-APPLE";

        /// <summary>
        /// Requires Sign in with Apple beside every other third-party login.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            ScannedFile? social = Scan.FirstCodeFileContainingAny(SocialTokens);
            if (social == null)
            {
                NotApplicable(result, "No other third-party login was detected.");
                return;
            }

            ScannedFile? apple = Scan.FirstCodeFileContainingAny(AppleTokens);
            if (apple == null)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app offers another third-party login but not Sign in with Apple.",
                    SocialTokens[0]));
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = "Sign in with Apple is offered beside the other logins.",
                FilePath = apple.Path,
                line = apple.LineOfAny(AppleTokens)
            });
        }
    }
}

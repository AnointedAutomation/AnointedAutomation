// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that a sign-up path comes with an in-app account deletion path, as App Store Review Guideline 5.1.1(v)
    /// requires.
    /// </summary>
    internal sealed class AppleAccountDeletionCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the app lets a person delete their account.
        /// </summary>
        private static readonly string[] DeletionTokens =
        {
            "deleteAccount", "deleteUser", "delete-account", "accountDeletion", "AccountDeletion", "deleteProfile"
        };

        /// <summary>
        /// The tokens that show the app lets a person create an account or sign in.
        /// </summary>
        private static readonly string[] SignUpTokens =
        {
            "createUser", "createUserWithEmailAndPassword", "signUp", "SignUp", "registerUser",
            "ASAuthorizationAppleIDProvider", "GoogleSignIn", "FBSDKLogin", "Auth0", "FirebaseAuth"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleAccountDeletionCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-ACCOUNT-DELETION";

        /// <summary>
        /// Requires an in-app deletion path whenever the code offers sign-up or sign-in.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            ScannedFile? signUp = Scan.FirstCodeFileContainingAny(SignUpTokens);
            if (signUp == null)
            {
                NotApplicable(result, "No account creation or sign-in path was detected.");
                return;
            }

            ScannedFile? deletion = Scan.FirstCodeFileContainingAny(DeletionTokens);
            if (deletion == null)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app offers account creation or sign-in but no in-app account deletion.",
                    SignUpTokens[0]));
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = "The app offers in-app account deletion.",
                FilePath = deletion.Path,
                line = deletion.LineOfAny(DeletionTokens)
            });
        }
    }
}

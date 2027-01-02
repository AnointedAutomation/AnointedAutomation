// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that an app offering sign-up offers in-app account deletion and a public web deletion link.
    /// </summary>
    internal sealed class GoogleAccountDeletionCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the app lets a person delete their account.
        /// </summary>
        private static readonly string[] DeletionTokens =
        {
            "deleteAccount", "deleteUser", "delete-account", "DeleteAccount", "accountDeletion"
        };

        /// <summary>
        /// The tokens that show the app lets a person create an account or sign in.
        /// </summary>
        private static readonly string[] SignUpTokens =
        {
            "FirebaseAuth", "createUser", "createUserWithEmailAndPassword", "signUp", "SignUp", "registerUser",
            "GoogleSignIn", "Auth0", "com.google.android.gms.auth"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleAccountDeletionCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-ACCOUNT-DELETION";

        /// <summary>
        /// Requires both an in-app deletion path and an https deletion page whenever sign-up exists.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            if (!Scan.ContainsAny(SignUpTokens))
            {
                NotApplicable(result, "No account creation or sign-in path was detected.");
                return;
            }

            ScannedFile? inApp = Scan.FirstCodeFileContainingAny(DeletionTokens);
            ScannedFile? web = FindDeletionUrl();

            if (inApp == null)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app offers sign-up but no in-app account deletion.",
                    SignUpTokens[0]));
            }

            if (web == null)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app offers sign-up but no public https deletion page was found.",
                    SignUpTokens[0]));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = "In-app account deletion is present.",
                FilePath = inApp!.Path,
                line = inApp.LineOfAny(DeletionTokens)
            });
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "url",
                Description = "A public deletion page is referenced by the project.",
                FilePath = web!.Path,
                line = web.LineOf("https://")
            });
        }

        /// <summary>
        /// Finds the first https URL that names account or data deletion.
        /// </summary>
        /// <returns>The file holding the URL, or null.</returns>
        private ScannedFile? FindDeletionUrl()
        {
            Regex url = new Regex(@"https?://[^\s""'<>)\(\]]+", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));
            foreach (ScannedFile file in Scan.Files)
            {
                foreach (Match match in url.ReadMatches(file.Text))
                {
                    string value = match.Value.ToLowerInvariant();
                    if (value.Contains("delete") && (value.Contains("account") || value.Contains("data")))
                    {
                        return file;
                    }
                }
            }

            return null;
        }
    }
}

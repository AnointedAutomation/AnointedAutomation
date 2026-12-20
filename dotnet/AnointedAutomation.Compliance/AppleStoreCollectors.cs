// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Checks that PrivacyInfo.xcprivacy is present and that every required-reason API category the code uses is
    /// declared with an allowed reason code.
    /// </summary>
    internal sealed class ApplePrivacyManifestCollector : AppStoreCollector
    {
        /// <summary>
        /// The required-reason API categories and the tokens that show each one is used.
        /// </summary>
        private static readonly KeyValuePair<string, string[]>[] RequiredReasonApis =
        {
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryUserDefaults",
                new[] { "UserDefaults", "NSUserDefaults" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryFileTimestamp",
                new[] { "attributesOfItem", "fileModificationDate", "creationDate" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategorySystemBootTime",
                new[] { "systemUptime", "mach_absolute_time" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryDiskSpace",
                new[] { "availableCapacity", "volumeAvailableCapacity" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryActiveKeyboard",
                new[] { "activeInputModes" })
        };

        /// <summary>
        /// The reason codes Apple allows for each category.
        /// </summary>
        private static readonly Dictionary<string, string[]> AllowedReasons = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["NSPrivacyAccessedAPICategoryUserDefaults"] = new[] { "CA92.1", "1C8F.1", "AC6B.1" },
            ["NSPrivacyAccessedAPICategoryFileTimestamp"] = new[] { "C617.1", "3B52.1", "DDA9.1" },
            ["NSPrivacyAccessedAPICategorySystemBootTime"] = new[] { "35F9.1", "8FFB.1" },
            ["NSPrivacyAccessedAPICategoryDiskSpace"] = new[] { "E174.1", "85F4.1" },
            ["NSPrivacyAccessedAPICategoryActiveKeyboard"] = new[] { "3B52.1", "54BD.1" }
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivacyManifestCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVACY-MANIFEST";

        /// <summary>
        /// Compares the required-reason APIs used in code with the categories declared in the privacy manifest.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            List<KeyValuePair<string, string>> used = UsedCategories();
            if (Scan.PrivacyManifests.Count == 0)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "No PrivacyInfo.xcprivacy privacy manifest was found.",
                    used.Count > 0 ? used[0].Value : null));
                if (used.Count > 0)
                {
                    List<string> categories = new List<string>();
                    foreach (KeyValuePair<string, string> category in used)
                    {
                        categories.Add(category.Key);
                    }

                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The code uses required-reason APIs but there is no manifest to declare: " + string.Join(", ", categories) + ".",
                        used[0].Value));
                }

                return;
            }

            Dictionary<string, List<string>> declared = DeclaredCategories();
            foreach (KeyValuePair<string, string> category in used)
            {
                if (!declared.ContainsKey(category.Key))
                {
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The code uses " + category.Key + " through " + category.Value + " but the privacy manifest does not declare it.",
                        category.Value));
                    continue;
                }

                List<string> reasons = declared[category.Key];
                if (reasons.Count == 0)
                {
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The privacy manifest declares " + category.Key + " without a reason code.",
                        category.Value));
                    continue;
                }

                bool allowed = false;
                foreach (string reason in reasons)
                {
                    if (Array.IndexOf(AllowedReasons[category.Key], reason) >= 0)
                    {
                        allowed = true;
                        break;
                    }
                }

                if (!allowed)
                {
                    result.Findings.Add(At(
                        FindingSeverity.Medium,
                        "The privacy manifest declares " + category.Key + " with no reason code Apple allows for it.",
                        category.Value));
                }
            }

            foreach (KeyValuePair<string, List<string>> declaration in declared)
            {
                if (AllowedReasons.ContainsKey(declaration.Key) && !Used(used, declaration.Key))
                {
                    result.Findings.Add(At(
                        FindingSeverity.Low,
                        "The privacy manifest declares " + declaration.Key + " but the code uses no API in that category.",
                        null));
                }
            }

            if (result.Findings.Count == 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "privacy-manifest",
                    Description = "The privacy manifest is present and declares every required-reason API category in use.",
                    FilePath = Scan.PrivacyManifests[0].Path,
                    line = 0
                });
                return;
            }

            result.status = HasSeriousFinding(result) ? ControlStatus.Fail : ControlStatus.Partial;
        }

        /// <summary>
        /// Reads the declared categories and reason codes from every privacy manifest.
        /// </summary>
        /// <returns>Each declared category with its reason codes.</returns>
        private Dictionary<string, List<string>> DeclaredCategories()
        {
            Dictionary<string, List<string>> declared = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (PlistDocument manifest in Scan.PrivacyManifests)
            {
                foreach (PlistDocument entry in manifest.GetDictionaryArray("NSPrivacyAccessedAPITypes"))
                {
                    string? category = entry.GetString("NSPrivacyAccessedAPIType");
                    if (string.IsNullOrWhiteSpace(category))
                    {
                        continue;
                    }

                    if (!declared.ContainsKey(category))
                    {
                        declared[category] = new List<string>();
                    }

                    foreach (string reason in entry.GetStringArray("NSPrivacyAccessedAPITypeReasons"))
                    {
                        declared[category].Add(reason);
                    }
                }
            }

            return declared;
        }

        /// <summary>
        /// Tells whether a result holds a High or Critical finding.
        /// </summary>
        /// <param name="result">The result to inspect.</param>
        /// <returns>True when a serious finding is present.</returns>
        private static bool HasSeriousFinding(ControlResult result)
        {
            foreach (Finding finding in result.Findings)
            {
                if (finding.severity == FindingSeverity.High || finding.severity == FindingSeverity.Critical)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether a category is in the used list.
        /// </summary>
        /// <param name="used">The categories in use.</param>
        /// <param name="category">The category to look for.</param>
        /// <returns>True when the category is used.</returns>
        private static bool Used(List<KeyValuePair<string, string>> used, string category)
        {
            foreach (KeyValuePair<string, string> entry in used)
            {
                if (string.Equals(entry.Key, category, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Lists the required-reason API categories the code uses, each with the token that proved it.
        /// </summary>
        /// <returns>The categories in use.</returns>
        private List<KeyValuePair<string, string>> UsedCategories()
        {
            List<KeyValuePair<string, string>> used = new List<KeyValuePair<string, string>>();
            foreach (KeyValuePair<string, string[]> api in RequiredReasonApis)
            {
                foreach (string token in api.Value)
                {
                    if (Scan.CodeContains(token))
                    {
                        used.Add(new KeyValuePair<string, string>(api.Key, token));
                        break;
                    }
                }
            }

            return used;
        }
    }

    /// <summary>
    /// Reports the App Privacy nutrition label draft generated from the data inventory. Submitting and confirming the
    /// label happens in App Store Connect, so the control always needs human evidence.
    /// </summary>
    internal sealed class ApplePrivacyLabelCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivacyLabelCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVACY-LABEL";

        /// <summary>
        /// Emits the generated draft as evidence and the console steps as a checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "draft",
                Description = "App Privacy draft: " + Inventory.Apple.Count + " data type(s), tracking "
                    + (Inventory.Tracking ? "declared" : "not declared") + ", "
                    + Inventory.Sdks.Count + " third-party SDK(s).",
                FilePath = null,
                line = 0
            });

            result.HumanEvidenceChecklist.Add("Review the generated App Privacy draft against the app's real data collection and submit it in App Store Connect.");
            result.HumanEvidenceChecklist.Add("Confirm every third-party SDK's data collection appears in the label, including analytics and crash reporting.");
            if (Inventory.Apple.Count == 0)
            {
                result.HumanEvidenceChecklist.Add("Confirm the app really collects no data before submitting an empty label.");
            }
        }
    }

    /// <summary>
    /// Checks that the App Tracking Transparency prompt and its purpose string are present before any tracking or IDFA
    /// use.
    /// </summary>
    internal sealed class AppleAttCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the app reads a tracking identifier or ships a tracking SDK.
        /// </summary>
        private static readonly string[] TrackingTokens =
        {
            "ASIdentifierManager", "advertisingIdentifier", "ATTrackingManager", "AppTrackingTransparency",
            "GoogleMobileAds", "AdMob", "FBSDK", "AppsFlyer", "AdjustSdk", "BranchSDK", "com.adjust.sdk", "io.branch"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleAttCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-ATT";

        /// <summary>
        /// Requires both the purpose string and an explicit authorization request when tracking is present.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            bool tracks = Scan.CodeContainsAny(TrackingTokens) || Inventory.Tracking;
            if (!tracks)
            {
                NotApplicable(result, "No tracking identifier or advertising SDK was detected.");
                return;
            }

            bool hasDescription = Scan.HasPlistString("NSUserTrackingUsageDescription");
            bool requestsPrompt = Scan.CodeContains("requestTrackingAuthorization");

            if (hasDescription && requestsPrompt)
            {
                result.status = ControlStatus.Pass;
                string? plist = Scan.InfoPlists.Count > 0 ? Scan.InfoPlists[0].Path : null;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "info-plist",
                    Description = "NSUserTrackingUsageDescription is present.",
                    FilePath = plist,
                    line = 0
                });
                ScannedFile? request = Scan.FirstCodeFileContaining("requestTrackingAuthorization");
                if (request != null)
                {
                    result.Evidence.Add(new EvidenceItem
                    {
                        Kind = "source",
                        Description = "The app requests tracking authorization before reading the identifier.",
                        FilePath = request.Path,
                        line = request.LineOf("requestTrackingAuthorization")
                    });
                }

                return;
            }

            result.status = ControlStatus.Fail;
            if (!hasDescription)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app uses tracking identifiers or a tracking SDK but Info.plist has no NSUserTrackingUsageDescription.",
                    "ASIdentifierManager"));
            }

            if (!requestsPrompt)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app uses tracking identifiers without calling ATTrackingManager.requestTrackingAuthorization.",
                    "ASIdentifierManager"));
            }
        }
    }

    /// <summary>
    /// Checks that a sign-up path comes with an in-app account deletion path, as App Store Review Guideline 5.1.1(v)
    /// requires.
    /// </summary>
    internal sealed class AppleAccountDeletionCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the app lets a person create an account or sign in.
        /// </summary>
        private static readonly string[] SignUpTokens =
        {
            "createUser", "createUserWithEmailAndPassword", "signUp", "SignUp", "registerUser",
            "ASAuthorizationAppleIDProvider", "GoogleSignIn", "FBSDKLogin", "Auth0", "FirebaseAuth"
        };

        /// <summary>
        /// The tokens that show the app lets a person delete their account.
        /// </summary>
        private static readonly string[] DeletionTokens =
        {
            "deleteAccount", "deleteUser", "delete-account", "accountDeletion", "AccountDeletion", "deleteProfile"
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

    /// <summary>
    /// Checks that Sign in with Apple is offered whenever other third-party logins are, as App Store Review Guideline
    /// 4.8 requires.
    /// </summary>
    internal sealed class AppleSignInCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show another third-party login is offered.
        /// </summary>
        private static readonly string[] SocialTokens =
        {
            "GoogleSignIn", "GIDSignIn", "FBSDKLogin", "FacebookLogin", "FacebookLoginButton",
            "Auth0", "MSAL", "Twitter", "LinkedIn"
        };

        /// <summary>
        /// The tokens that show Sign in with Apple is offered.
        /// </summary>
        private static readonly string[] AppleTokens =
        {
            "ASAuthorizationAppleIDProvider", "SignInWithAppleButton", "ASAuthorizationAppleIDButton", "ASAuthorizationController"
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
        /// The tokens that show an in-app purchase implementation.
        /// </summary>
        private static readonly string[] StoreKitTokens =
        {
            "StoreKit", "SKPaymentQueue", "SKProduct", "SKProductsRequest", "com.revenuecat"
        };

        /// <summary>
        /// The tokens that show an outside payment implementation.
        /// </summary>
        private static readonly string[] ExternalPaymentTokens =
        {
            "STPAPIClient", "com.stripe", "StripeAPI", "Braintree", "PayPal", "Paddle", "checkout.stripe.com", "buy.stripe.com"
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

    /// <summary>
    /// Checks that Info.plist carries a non-blank purpose string for every permission-gated API the code calls.
    /// </summary>
    internal sealed class AppleInfoPlistUsageCollector : AppStoreCollector
    {
        /// <summary>
        /// The API tokens to check and the purpose-string keys each one needs.
        /// </summary>
        private static readonly UsageRule[] Rules =
        {
            new UsageRule(new[] { "AVCaptureSession", "AVCaptureDevice", "UIImagePickerController" }, new[] { "NSCameraUsageDescription" }, "camera"),
            new UsageRule(new[] { "AVAudioRecorder", "AVAudioEngine" }, new[] { "NSMicrophoneUsageDescription" }, "microphone"),
            new UsageRule(new[] { "CLLocationManager", "requestWhenInUseAuthorization", "startUpdatingLocation" }, new[] { "NSLocationWhenInUseUsageDescription" }, "location"),
            new UsageRule(new[] { "PHPhotoLibrary", "PHPickerViewController" }, new[] { "NSPhotoLibraryUsageDescription" }, "photo library"),
            new UsageRule(new[] { "CNContactStore" }, new[] { "NSContactsUsageDescription" }, "contacts"),
            new UsageRule(new[] { "EKEventStore" }, new[] { "NSCalendarsUsageDescription" }, "calendar"),
            new UsageRule(new[] { "CBCentralManager" }, new[] { "NSBluetoothAlwaysUsageDescription" }, "Bluetooth"),
            new UsageRule(new[] { "CMMotionActivityManager", "CMPedometer" }, new[] { "NSMotionUsageDescription" }, "motion"),
            new UsageRule(new[] { "HKHealthStore" }, new[] { "NSHealthShareUsageDescription" }, "health"),
            new UsageRule(new[] { "SFSpeechRecognizer" }, new[] { "NSSpeechRecognitionUsageDescription" }, "speech recognition"),
            new UsageRule(new[] { "LAContext" }, new[] { "NSFaceIDUsageDescription" }, "Face ID"),
            new UsageRule(new[] { "NFCNDEFReaderSession" }, new[] { "NFCReaderUsageDescription" }, "NFC"),
            new UsageRule(new[] { "HMHomeManager" }, new[] { "NSHomeKitUsageDescription" }, "HomeKit")
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleInfoPlistUsageCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-INFO-PLIST-USAGE";

        /// <summary>
        /// Requires a purpose string for every detected permission and an always-location string for always access.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            foreach (UsageRule rule in Rules)
            {
                if (!Scan.CodeContainsAny(rule.Tokens))
                {
                    continue;
                }

                bool hasKey = false;
                foreach (string key in rule.Keys)
                {
                    if (Scan.HasPlistString(key))
                    {
                        hasKey = true;
                    }
                }

                if (!hasKey)
                {
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The app uses the " + rule.Label + " but Info.plist has no " + string.Join(" or ", rule.Keys) + ".",
                        rule.Tokens[0]));
                }
            }

            if (Scan.CodeContains("requestAlwaysAuthorization") && !Scan.HasPlistString("NSLocationAlwaysAndWhenInUseUsageDescription"))
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app asks for always-on location but Info.plist has no NSLocationAlwaysAndWhenInUseUsageDescription.",
                    "requestAlwaysAuthorization"));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "info-plist",
                Description = "Info.plist carries a purpose string for every permission-gated API the code calls.",
                FilePath = Scan.InfoPlists[0].Path,
                line = 0
            });
        }

        /// <summary>
        /// One API-to-purpose-string rule.
        /// </summary>
        private sealed class UsageRule
        {
            /// <summary>
            /// Creates a rule.
            /// </summary>
            /// <param name="tokens">The tokens that show the API is used.</param>
            /// <param name="keys">The purpose-string keys that cover it.</param>
            /// <param name="label">The permission name used in messages.</param>
            public UsageRule(string[] tokens, string[] keys, string label)
            {
                Tokens = tokens;
                Keys = keys;
                Label = label;
            }

            /// <summary>
            /// The purpose-string keys that cover the API.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string[] Keys { get; }

            /// <summary>
            /// The permission name used in messages.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string Label { get; }

            /// <summary>
            /// The tokens that show the API is used.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string[] Tokens { get; }
        }
    }

    /// <summary>
    /// Checks that the app does not use private APIs or private frameworks.
    /// </summary>
    internal sealed class ApplePrivateApiCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show a private API or private framework is used.
        /// </summary>
        private static readonly string[] PrivateApiTokens =
        {
            "PrivateFrameworks", "NSClassFromString(@\"UI", "NSClassFromString(@\"_", "performSelector:@selector(_",
            "NSSelectorFromString(@\"_", "@selector(_", "class-dump"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivateApiCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVATE-APIS";

        /// <summary>
        /// Reports each private API token it finds.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            foreach (string token in PrivateApiTokens)
            {
                if (!Scan.CodeContains(token))
                {
                    continue;
                }

                result.Findings.Add(At(
                    FindingSeverity.Critical,
                    "The app uses a private API or private framework: " + token + ".",
                    token));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = "No private API or private framework token was found in the app's code.",
                FilePath = null,
                line = 0
            });
        }
    }

    /// <summary>
    /// Checks that App Transport Security exceptions are explicit and justified: no arbitrary loads, and every
    /// domain exception recorded for a person to justify.
    /// </summary>
    internal sealed class AppleAtsCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleAtsCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-ATS";

        /// <summary>
        /// Reports arbitrary loads as a failure and domain exceptions as human evidence.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            List<string> domains = new List<string>();
            foreach (PlistDocument plist in Scan.InfoPlists)
            {
                PlistDocument? ats = plist.GetDictionary("NSAppTransportSecurity");
                if (ats == null)
                {
                    continue;
                }

                if (ats.GetBoolean("NSAllowsArbitraryLoads") == true)
                {
                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        plist.Path,
                        FindingSeverity.High,
                        "Info.plist allows arbitrary insecure HTTP loads through NSAllowsArbitraryLoads."));
                    return;
                }

                PlistDocument? exceptions = ats.GetDictionary("NSExceptionDomains");
                if (exceptions != null)
                {
                    foreach (string domain in exceptions.Keys)
                    {
                        if (!domains.Contains(domain))
                        {
                            domains.Add(domain);
                        }
                    }
                }
            }

            if (domains.Count > 0)
            {
                result.status = ControlStatus.NeedsHumanEvidence;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "info-plist",
                    Description = "App Transport Security exceptions declared for: " + string.Join(", ", domains) + ".",
                    FilePath = Scan.InfoPlists[0].Path,
                    line = 0
                });
                foreach (string domain in domains)
                {
                    result.HumanEvidenceChecklist.Add("Justify the ATS exception for " + domain + " in the App Review notes, or remove it.");
                }

                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "info-plist",
                Description = "No App Transport Security exception is declared.",
                FilePath = Scan.InfoPlists[0].Path,
                line = 0
            });
        }
    }

    /// <summary>
    /// Reports the App Store Connect metadata only a person can supply: age rating, screenshots, previews, review notes,
    /// a demo account and the export compliance answers.
    /// </summary>
    internal sealed class AppleReviewMetadataCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleReviewMetadataCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-REVIEW-METADATA";

        /// <summary>
        /// Lists the console metadata a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "console",
                Description = "App Store Connect metadata is not stored in the repository and cannot be checked from code.",
                FilePath = null,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the App Store age rating questionnaire and confirm the result suits the app's content.");
            result.HumanEvidenceChecklist.Add("Supply screenshots and previews for every required device size.");
            result.HumanEvidenceChecklist.Add("Write App Review notes and provide a demo account when the app requires sign-in.");
            result.HumanEvidenceChecklist.Add("Answer the export compliance questions for the encryption the app uses.");
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One data collection signal, worded for both stores: Apple's privacy label category and Google's Data safety
    /// category for the same fact.
    /// </summary>
    internal sealed class DataSignal
    {
        /// <summary>
        /// The Apple privacy label category.
        /// </summary>
        public string AppleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Apple privacy label detail.
        /// </summary>
        public string AppleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety category.
        /// </summary>
        public string GoogleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety detail.
        /// </summary>
        public string GoogleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Apple purpose, for example <c>App Functionality</c>.
        /// </summary>
        public string ApplePurpose { get; set; } = string.Empty;

        /// <summary>
        /// The Google purpose, for example <c>Analytics</c>.
        /// </summary>
        public string GooglePurpose { get; set; } = string.Empty;

        /// <summary>
        /// True when the data is linked to the user's identity.
        /// </summary>
        public bool LinkedToUser { get; set; }

        /// <summary>
        /// True when the data is used for tracking.
        /// </summary>
        public bool UsedForTracking { get; set; }

        /// <summary>
        /// True when a third-party SDK receives the data.
        /// </summary>
        public bool SharedWithThirdParties { get; set; }
    }

    /// <summary>
    /// A third-party SDK found in the project, with the data it is known to collect.
    /// </summary>
    internal sealed class DetectedSdk
    {
        /// <summary>
        /// The stable id of the SDK.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The display name of the SDK.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// True when the SDK reports crashes.
        /// </summary>
        public bool CrashReporting { get; set; }

        /// <summary>
        /// True when the SDK reports analytics.
        /// </summary>
        public bool Analytics { get; set; }

        /// <summary>
        /// True when the SDK serves or measures advertising.
        /// </summary>
        public bool Advertising { get; set; }

        /// <summary>
        /// The data signals the SDK contributes.
        /// </summary>
        public List<DataSignal> Signals { get; set; } = new List<DataSignal>();
    }

    /// <summary>
    /// The data inventory of one checkout: the third-party SDKs found and the data types they and the app's own code
    /// collect, rendered into an Apple privacy label draft and a Google Data safety draft.
    /// </summary>
    internal sealed class StoreDataInventory
    {
        /// <summary>
        /// The Apple privacy label data types.
        /// </summary>
        public List<DataCategoryDraft> Apple { get; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The Google Data safety collected data types.
        /// </summary>
        public List<DataCategoryDraft> Google { get; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The Google Data safety shared data types.
        /// </summary>
        public List<DataCategoryDraft> GoogleShared { get; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The third-party SDKs found.
        /// </summary>
        public List<DetectedSdk> Sdks { get; } = new List<DetectedSdk>();

        /// <summary>
        /// True when any detected data is used for tracking.
        /// </summary>
        public bool Tracking { get; set; }

        /// <summary>
        /// The tracking domains declared in the privacy manifest.
        /// </summary>
        public List<string> TrackingDomains { get; } = new List<string>();

        /// <summary>
        /// Builds the inventory from the scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The data inventory.</returns>
        public static StoreDataInventory Build(MobileProjectScan scan)
        {
            StoreDataInventory inventory = new StoreDataInventory();
            inventory.AddSdks(scan);
            inventory.AddFirstPartyData(scan);
            inventory.ReadManifest(scan);

            foreach (DataCategoryDraft item in inventory.Apple)
            {
                if (item.usedForTracking)
                {
                    inventory.Tracking = true;
                }
            }

            if (scan.CodeContainsAny("ASIdentifierManager", "advertisingIdentifier", "ATTrackingManager") || inventory.Tracking)
            {
                inventory.Tracking = true;
            }

            return inventory;
        }

        /// <summary>
        /// Detects the known third-party SDKs in dependency files and source code and adds their data signals.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        private void AddSdks(MobileProjectScan scan)
        {
            foreach (SdkRule rule in SdkRules())
            {
                if (!scan.ContainsAny(rule.Tokens))
                {
                    continue;
                }

                DetectedSdk sdk = new DetectedSdk
                {
                    Id = rule.Id,
                    Name = rule.Name,
                    CrashReporting = rule.CrashReporting,
                    Analytics = rule.Analytics,
                    Advertising = rule.Advertising
                };
                foreach (DataSignal signal in rule.Signals())
                {
                    sdk.Signals.Add(signal);
                    Add(signal);
                }

                Sdks.Add(sdk);
            }
        }

        /// <summary>
        /// Adds the data the app's own code collects, detected from the platform APIs it calls.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        private void AddFirstPartyData(MobileProjectScan scan)
        {
            if (scan.CodeContainsAny(
                "createUser", "createUserWithEmailAndPassword", "signUp", "SignUp", "registerUser",
                "FirebaseAuth", "GoogleSignIn", "GIDSignIn", "FBSDKLogin", "Auth0", "ASAuthorizationAppleIDProvider"))
            {
                Add(Signal("Contact Info", "Email Address", "Personal info", "Email address", "App Functionality", "App functionality", true, false));
                Add(Signal("Contact Info", "Name", "Personal info", "Name", "App Functionality", "App functionality", true, false));
                Add(Signal("Identifiers", "User ID", "Personal info", "User IDs", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("CLLocationManager", "FusedLocationProviderClient", "LocationManager", "getLastLocation", "requestLocationUpdates"))
            {
                Add(Signal("Location", "Precise Location", "Location", "Precise location", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("AVCaptureSession", "AVCaptureDevice", "UIImagePickerController", "CameraX", "CameraManager"))
            {
                Add(Signal("User Content", "Photos or Videos", "Photos and videos", "Photos", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("AVAudioRecorder", "AVAudioEngine", "AudioRecord", "MediaRecorder", "getUserMedia"))
            {
                Add(Signal("User Content", "Audio Data", "Audio", "Voice or sound recordings", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("PHPhotoLibrary", "PHPickerViewController", "MediaStore.Images", "PickVisualMedia"))
            {
                Add(Signal("User Content", "Photos or Videos", "Photos and videos", "Photos", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("CNContactStore", "ContactsContract"))
            {
                Add(Signal("Contacts", "Contacts", "Contacts", "Contacts", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("HKHealthStore", "HealthConnectClient"))
            {
                Add(Signal("Health & Fitness", "Health", "Health and fitness", "Health info", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("StoreKit", "SKPaymentQueue", "BillingClient", "com.android.billingclient"))
            {
                Add(Signal("Purchases", "Purchase History", "Financial info", "Purchase history", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("STPAPIClient", "com.stripe", "Braintree", "PayPal", "Paddle"))
            {
                Add(Signal("Financial Info", "Payment Info", "Financial info", "Payment info", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("UNUserNotificationCenter", "FirebaseMessaging", "OneSignal", "NotificationManagerCompat"))
            {
                Add(Signal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "App Functionality", "App functionality", true, false));
            }

            if (scan.CodeContainsAny("identifierForVendor", "Settings.Secure.ANDROID_ID", "getAndroidId"))
            {
                Add(Signal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", true, false));
            }
        }

        /// <summary>
        /// Reads the privacy manifest's tracking flag and tracking domains into the inventory.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        private void ReadManifest(MobileProjectScan scan)
        {
            foreach (PlistDocument manifest in scan.PrivacyManifests)
            {
                bool? tracking = manifest.GetBoolean("NSPrivacyTracking");
                if (tracking == true)
                {
                    Tracking = true;
                }

                foreach (string domain in manifest.GetStringArray("NSPrivacyTrackingDomains"))
                {
                    if (!string.IsNullOrWhiteSpace(domain) && !TrackingDomains.Contains(domain))
                    {
                        TrackingDomains.Add(domain);
                    }
                }
            }
        }

        /// <summary>
        /// Merges one signal into both store drafts.
        /// </summary>
        /// <param name="signal">The signal to add.</param>
        private void Add(DataSignal signal)
        {
            Merge(Apple, signal.AppleCategory, signal.AppleDetail, signal.ApplePurpose, signal.LinkedToUser, signal.UsedForTracking, false);
            Merge(Google, signal.GoogleCategory, signal.GoogleDetail, signal.GooglePurpose, signal.LinkedToUser, false, signal.SharedWithThirdParties);
            if (signal.SharedWithThirdParties)
            {
                Merge(GoogleShared, signal.GoogleCategory, signal.GoogleDetail, signal.GooglePurpose, signal.LinkedToUser, false, true);
            }
        }

        /// <summary>
        /// Merges one data type into a list, combining purposes and flags when the type is already present.
        /// </summary>
        /// <param name="items">The list to merge into.</param>
        /// <param name="category">The category.</param>
        /// <param name="detail">The detail.</param>
        /// <param name="purpose">The purpose.</param>
        /// <param name="linkedToUser">Whether the data is linked to the user.</param>
        /// <param name="usedForTracking">Whether the data is used for tracking.</param>
        /// <param name="shared">Whether the data is shared.</param>
        private static void Merge(
            List<DataCategoryDraft> items,
            string category,
            string detail,
            string purpose,
            bool linkedToUser,
            bool usedForTracking,
            bool shared)
        {
            foreach (DataCategoryDraft existing in items)
            {
                if (string.Equals(existing.Category, category, StringComparison.Ordinal)
                    && string.Equals(existing.Detail, detail, StringComparison.Ordinal))
                {
                    if (!existing.Purposes.Contains(purpose))
                    {
                        existing.Purposes.Add(purpose);
                    }

                    existing.linkedToUser = existing.linkedToUser || linkedToUser;
                    existing.usedForTracking = existing.usedForTracking || usedForTracking;
                    existing.sharedWithThirdParties = existing.sharedWithThirdParties || shared;
                    return;
                }
            }

            DataCategoryDraft item = new DataCategoryDraft
            {
                Category = category,
                Detail = detail,
                linkedToUser = linkedToUser,
                usedForTracking = usedForTracking,
                sharedWithThirdParties = shared
            };
            item.Purposes.Add(purpose);
            items.Add(item);
        }

        /// <summary>
        /// Builds one signal.
        /// </summary>
        /// <param name="appleCategory">The Apple category.</param>
        /// <param name="appleDetail">The Apple detail.</param>
        /// <param name="googleCategory">The Google category.</param>
        /// <param name="googleDetail">The Google detail.</param>
        /// <param name="applePurpose">The Apple purpose.</param>
        /// <param name="googlePurpose">The Google purpose.</param>
        /// <param name="linkedToUser">Whether the data is linked to the user.</param>
        /// <param name="tracking">Whether the data is used for tracking.</param>
        /// <returns>The signal.</returns>
        private static DataSignal Signal(
            string appleCategory,
            string appleDetail,
            string googleCategory,
            string googleDetail,
            string applePurpose,
            string googlePurpose,
            bool linkedToUser,
            bool tracking)
        {
            return new DataSignal
            {
                AppleCategory = appleCategory,
                AppleDetail = appleDetail,
                GoogleCategory = googleCategory,
                GoogleDetail = googleDetail,
                ApplePurpose = applePurpose,
                GooglePurpose = googlePurpose,
                LinkedToUser = linkedToUser,
                UsedForTracking = tracking,
                SharedWithThirdParties = false
            };
        }

        /// <summary>
        /// Builds the SDK table: the tokens that identify each SDK and the data it is known to collect.
        /// </summary>
        /// <returns>The SDK rules.</returns>
        private static List<SdkRule> SdkRules()
        {
            List<SdkRule> rules = new List<SdkRule>
            {
                new SdkRule(
                    "firebase-analytics",
                    "Firebase Analytics",
                    new[] { "FirebaseAnalytics", "firebase-analytics", "firebase_analytics", "Firebase/Analytics" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", false),
                        SharedSignal("Diagnostics", "Other Diagnostic Data", "App info and performance", "Diagnostics", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "firebase-crashlytics",
                    "Firebase Crashlytics",
                    new[] { "Crashlytics", "firebase-crashlytics", "firebase_crashlytics" },
                    true,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Diagnostics", "Crash Data", "App info and performance", "Crash logs", "App Functionality", "App functionality", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "App Functionality", "App functionality", false)
                    }),
                new SdkRule(
                    "sentry",
                    "Sentry",
                    new[] { "Sentry", "sentry_flutter", "io.sentry" },
                    true,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Diagnostics", "Crash Data", "App info and performance", "Crash logs", "App Functionality", "App functionality", false),
                        SharedSignal("Diagnostics", "Other Diagnostic Data", "App info and performance", "Diagnostics", "Analytics", "Analytics", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "admob",
                    "Google AdMob",
                    new[] { "GoogleMobileAds", "AdMob", "play-services-ads", "firebase-ads", "com.google.android.gms.ads" },
                    false,
                    true,
                    true,
                    () => new List<DataSignal>
                    {
                        SharedTrackingSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics"),
                        SharedTrackingSignal("Identifiers", "Advertising Data", "Device or other IDs", "Advertising ID", "Third-Party Advertising", "Advertising or marketing"),
                        SharedSignal("Usage Data", "Advertising Data", "App activity", "Other actions", "Analytics", "Analytics", false),
                        SharedSignal("Location", "Coarse Location", "Location", "Approximate location", "Third-Party Advertising", "Advertising or marketing", true)
                    }),
                new SdkRule(
                    "facebook-sdk",
                    "Meta (Facebook) SDK",
                    new[] { "FBSDK", "FacebookLogin", "FacebookCore", "com.facebook.android", "facebook_app_id" },
                    false,
                    true,
                    true,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Contact Info", "Email Address", "Personal info", "Email address", "App Functionality", "App functionality", true),
                        SharedSignal("Identifiers", "User ID", "Personal info", "User IDs", "App Functionality", "App functionality", true),
                        SharedTrackingSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics"),
                        SharedTrackingSignal("Identifiers", "Advertising Data", "Device or other IDs", "Advertising ID", "Third-Party Advertising", "Advertising or marketing")
                    }),
                new SdkRule(
                    "google-sign-in",
                    "Google Sign-In",
                    new[] { "GoogleSignIn", "GIDSignIn", "play-services-auth" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Contact Info", "Email Address", "Personal info", "Email address", "App Functionality", "App functionality", true),
                        SharedSignal("Contact Info", "Name", "Personal info", "Name", "App Functionality", "App functionality", true),
                        SharedSignal("Identifiers", "User ID", "Personal info", "User IDs", "App Functionality", "App functionality", true)
                    }),
                new SdkRule(
                    "auth0",
                    "Auth0",
                    new[] { "Auth0", "com.auth0" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Contact Info", "Email Address", "Personal info", "Email address", "App Functionality", "App functionality", true),
                        SharedSignal("Identifiers", "User ID", "Personal info", "User IDs", "App Functionality", "App functionality", true)
                    }),
                new SdkRule(
                    "amplitude",
                    "Amplitude",
                    new[] { "Amplitude", "com.amplitude" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "mixpanel",
                    "Mixpanel",
                    new[] { "Mixpanel", "com.mixpanel" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "segment",
                    "Segment",
                    new[] { "com.segment.analytics", "Analytics-Swift", "analytics-react-native" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false),
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "onesignal",
                    "OneSignal",
                    new[] { "OneSignal", "onesignal" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "App Functionality", "App functionality", false),
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "appsflyer",
                    "AppsFlyer",
                    new[] { "AppsFlyer", "appsflyer" },
                    false,
                    true,
                    true,
                    () => new List<DataSignal>
                    {
                        SharedTrackingSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics"),
                        SharedTrackingSignal("Identifiers", "Advertising Data", "Device or other IDs", "Advertising ID", "Third-Party Advertising", "Advertising or marketing"),
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "adjust",
                    "Adjust",
                    new[] { "AdjustSdk", "com.adjust.sdk" },
                    false,
                    true,
                    true,
                    () => new List<DataSignal>
                    {
                        SharedTrackingSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics"),
                        SharedTrackingSignal("Identifiers", "Advertising Data", "Device or other IDs", "Advertising ID", "Third-Party Advertising", "Advertising or marketing")
                    }),
                new SdkRule(
                    "branch",
                    "Branch",
                    new[] { "BranchSDK", "io.branch" },
                    false,
                    true,
                    true,
                    () => new List<DataSignal>
                    {
                        SharedTrackingSignal("Identifiers", "Device ID", "Device or other IDs", "Device or other IDs", "Analytics", "Analytics"),
                        SharedSignal("Usage Data", "Product Interaction", "App activity", "App interactions", "Analytics", "Analytics", false)
                    }),
                new SdkRule(
                    "stripe",
                    "Stripe",
                    new[] { "STPAPIClient", "com.stripe", "StripeAPI", "stripe-android" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Financial Info", "Payment Info", "Financial info", "Payment info", "App Functionality", "App functionality", true),
                        SharedSignal("Purchases", "Purchase History", "Financial info", "Purchase history", "App Functionality", "App functionality", true)
                    }),
                new SdkRule(
                    "braintree",
                    "Braintree",
                    new[] { "Braintree", "com.braintreepayments" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Financial Info", "Payment Info", "Financial info", "Payment info", "App Functionality", "App functionality", true)
                    }),
                new SdkRule(
                    "paypal",
                    "PayPal",
                    new[] { "PayPal", "com.paypal" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Financial Info", "Payment Info", "Financial info", "Payment info", "App Functionality", "App functionality", true)
                    }),
                new SdkRule(
                    "revenuecat",
                    "RevenueCat",
                    new[] { "RevenueCat", "com.revenuecat" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal("Purchases", "Purchase History", "Financial info", "Purchase history", "App Functionality", "App functionality", true),
                        SharedSignal("Identifiers", "User ID", "Personal info", "User IDs", "Analytics", "Analytics", true)
                    })
            };

            return rules;
        }

        /// <summary>
        /// Builds a signal shared with a third-party SDK.
        /// </summary>
        /// <param name="appleCategory">The Apple category.</param>
        /// <param name="appleDetail">The Apple detail.</param>
        /// <param name="googleCategory">The Google category.</param>
        /// <param name="googleDetail">The Google detail.</param>
        /// <param name="applePurpose">The Apple purpose.</param>
        /// <param name="googlePurpose">The Google purpose.</param>
        /// <param name="linkedToUser">Whether the data is linked to the user.</param>
        /// <returns>The signal.</returns>
        private static DataSignal SharedSignal(
            string appleCategory,
            string appleDetail,
            string googleCategory,
            string googleDetail,
            string applePurpose,
            string googlePurpose,
            bool linkedToUser)
        {
            DataSignal signal = Signal(appleCategory, appleDetail, googleCategory, googleDetail, applePurpose, googlePurpose, linkedToUser, false);
            signal.SharedWithThirdParties = true;
            return signal;
        }

        /// <summary>
        /// Builds a tracking signal shared with a third-party SDK.
        /// </summary>
        /// <param name="appleCategory">The Apple category.</param>
        /// <param name="appleDetail">The Apple detail.</param>
        /// <param name="googleCategory">The Google category.</param>
        /// <param name="googleDetail">The Google detail.</param>
        /// <param name="applePurpose">The Apple purpose.</param>
        /// <param name="googlePurpose">The Google purpose.</param>
        /// <returns>The signal.</returns>
        private static DataSignal SharedTrackingSignal(
            string appleCategory,
            string appleDetail,
            string googleCategory,
            string googleDetail,
            string applePurpose,
            string googlePurpose)
        {
            DataSignal signal = SharedSignal(appleCategory, appleDetail, googleCategory, googleDetail, applePurpose, googlePurpose, true);
            signal.UsedForTracking = true;
            return signal;
        }

        /// <summary>
        /// One SDK detection rule.
        /// </summary>
        private sealed class SdkRule
        {
            /// <summary>
            /// Creates a rule.
            /// </summary>
            /// <param name="id">The stable id.</param>
            /// <param name="name">The display name.</param>
            /// <param name="tokens">The tokens that identify the SDK.</param>
            /// <param name="crashReporting">Whether it reports crashes.</param>
            /// <param name="analytics">Whether it reports analytics.</param>
            /// <param name="advertising">Whether it serves or measures advertising.</param>
            /// <param name="signals">Builds the data signals.</param>
            public SdkRule(
                string id,
                string name,
                string[] tokens,
                bool crashReporting,
                bool analytics,
                bool advertising,
                Func<List<DataSignal>> signals)
            {
                Id = id;
                Name = name;
                Tokens = tokens;
                CrashReporting = crashReporting;
                Analytics = analytics;
                Advertising = advertising;
                SignalFactory = signals;
            }

            /// <summary>
            /// The stable id.
            /// </summary>
            public string Id { get; }

            /// <summary>
            /// The display name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// The tokens that identify the SDK.
            /// </summary>
            public string[] Tokens { get; }

            /// <summary>
            /// True when the SDK reports crashes.
            /// </summary>
            public bool CrashReporting { get; }

            /// <summary>
            /// True when the SDK reports analytics.
            /// </summary>
            public bool Analytics { get; }

            /// <summary>
            /// True when the SDK serves or measures advertising.
            /// </summary>
            public bool Advertising { get; }

            /// <summary>
            /// Builds the data signals of the SDK.
            /// </summary>
            public Func<List<DataSignal>> SignalFactory { get; }

            /// <summary>
            /// Builds the data signals of the SDK.
            /// </summary>
            /// <returns>The signals.</returns>
            public List<DataSignal> Signals()
            {
                return SignalFactory();
            }
        }
    }
}

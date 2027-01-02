// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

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
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string AppleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Apple privacy label detail.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string AppleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Apple purpose, for example <c>App Functionality</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string ApplePurpose { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety category.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string GoogleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety detail.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string GoogleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Google purpose, for example <c>Analytics</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public string GooglePurpose { get; set; } = string.Empty;

        /// <summary>
        /// True when the data is linked to the user's identity.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        public bool LinkedToUser { get; set; }

        /// <summary>
        /// True when a third-party SDK receives the data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        public bool SharedWithThirdParties { get; set; }

        /// <summary>
        /// True when the data is used for tracking.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        public bool UsedForTracking { get; set; }
    }

    /// <summary>
    /// A third-party SDK found in the project, with the data it is known to collect.
    /// </summary>
    internal sealed class DetectedSdk
    {
        /// <summary>
        /// True when the SDK serves or measures advertising.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Advertising { get; set; }

        /// <summary>
        /// True when the SDK reports analytics.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Analytics { get; set; }

        /// <summary>
        /// True when the SDK reports crashes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool CrashReporting { get; set; }

        /// <summary>
        /// The stable id of the SDK.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The display name of the SDK.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The data signals the SDK contributes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<DataSignal> Signals { get; set; } = new List<DataSignal>();
    }

    /// <summary>
    /// The data inventory of one checkout: the third-party SDKs found and the data types they and the app's own code
    /// collect, rendered into an Apple privacy label draft and a Google Data safety draft.
    /// </summary>
    internal sealed class StoreDataInventory
    {

        private const string AaDuplicateLiteral1 = "Identifiers";
        private const string AaDuplicateLiteral2 = "Device or other IDs";
        private const string AaDuplicateLiteral3 = "Personal info";
        private const string AaDuplicateLiteral4 = "Diagnostics";
        private const string AaDuplicateLiteral5 = "Auth0";
        private const string AaDuplicateLiteral6 = "Braintree";
        private const string AaDuplicateLiteral7 = "PayPal";
        private const string AaDuplicateLiteral8 = "OneSignal";
        private const string ContactsLabel = "Contacts";

        private const string LocationLabel = "Location";

        private static readonly DataLabels AdvertisingActivity = new DataLabels("Usage Data", "Advertising Data", "App activity", "Other actions");
        private static readonly DataLabels AdvertisingId = new DataLabels(AaDuplicateLiteral1, "Advertising Data", AaDuplicateLiteral2, "Advertising ID");

        private static readonly PurposeLabels AdvertisingPurpose = new PurposeLabels("Third-Party Advertising", "Advertising or marketing");
        private static readonly PurposeLabels AnalyticsPurpose = new PurposeLabels("Analytics", "Analytics");
        private static readonly DataLabels AudioData = new DataLabels("User Content", "Audio Data", "Audio", "Voice or sound recordings");
        private static readonly DataLabels CoarseLocation = new DataLabels(LocationLabel, "Coarse Location", LocationLabel, "Approximate location");
        private static readonly DataLabels ContactName = new DataLabels("Contact Info", "Name", AaDuplicateLiteral3, "Name");
        private static readonly DataLabels Contacts = new DataLabels(ContactsLabel, ContactsLabel, ContactsLabel, ContactsLabel);
        private static readonly DataLabels CrashData = new DataLabels(AaDuplicateLiteral4, "Crash Data", "App info and performance", "Crash logs");
        private static readonly DataLabels DeviceId = new DataLabels(AaDuplicateLiteral1, "Device ID", AaDuplicateLiteral2, AaDuplicateLiteral2);
        private static readonly DataLabels EmailAddress = new DataLabels("Contact Info", "Email Address", AaDuplicateLiteral3, "Email address");
        private static readonly PurposeLabels Functionality = new PurposeLabels("App Functionality", "App functionality");
        private static readonly DataLabels Health = new DataLabels("Health & Fitness", "Health", "Health and fitness", "Health info");
        private static readonly DataLabels OtherDiagnosticData = new DataLabels(AaDuplicateLiteral4, "Other Diagnostic Data", "App info and performance", AaDuplicateLiteral4);
        private static readonly DataLabels PaymentInfo = new DataLabels("Financial Info", "Payment Info", "Financial info", "Payment info");
        private static readonly DataLabels PhotosOrVideos = new DataLabels("User Content", "Photos or Videos", "Photos and videos", "Photos");
        private static readonly DataLabels PreciseLocation = new DataLabels(LocationLabel, "Precise Location", LocationLabel, "Precise location");
        private static readonly DataLabels ProductInteraction = new DataLabels("Usage Data", "Product Interaction", "App activity", "App interactions");
        private static readonly DataLabels PurchaseHistory = new DataLabels("Purchases", "Purchase History", "Financial info", "Purchase history");

        private static readonly DataLabels UserId = new DataLabels(AaDuplicateLiteral1, "User ID", AaDuplicateLiteral3, "User IDs");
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
        /// Adds the data the app's own code collects, detected from the platform APIs it calls.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        private void AddFirstPartyData(MobileProjectScan scan)
        {
            if (scan.CodeContainsAny(
                "createUser", "createUserWithEmailAndPassword", "signUp", "SignUp", "registerUser",
                "FirebaseAuth", "GoogleSignIn", "GIDSignIn", "FBSDKLogin", AaDuplicateLiteral5, "ASAuthorizationAppleIDProvider"))
            {
                Add(Signal(EmailAddress, Functionality, true, false));
                Add(Signal(ContactName, Functionality, true, false));
                Add(Signal(UserId, Functionality, true, false));
            }

            if (scan.CodeContainsAny("CLLocationManager", "FusedLocationProviderClient", "LocationManager", "getLastLocation", "requestLocationUpdates"))
            {
                Add(Signal(PreciseLocation, Functionality, true, false));
            }

            AddMediaData(scan);

            if (scan.CodeContainsAny("CNContactStore", "ContactsContract"))
            {
                Add(Signal(Contacts, Functionality, true, false));
            }

            if (scan.CodeContainsAny("HKHealthStore", "HealthConnectClient"))
            {
                Add(Signal(Health, Functionality, true, false));
            }

            if (scan.CodeContainsAny("StoreKit", "SKPaymentQueue", "BillingClient", "com.android.billingclient"))
            {
                Add(Signal(PurchaseHistory, Functionality, true, false));
            }

            if (scan.CodeContainsAny("STPAPIClient", "com.stripe", AaDuplicateLiteral6, AaDuplicateLiteral7, "Paddle"))
            {
                Add(Signal(PaymentInfo, Functionality, true, false));
            }

            if (scan.CodeContainsAny("UNUserNotificationCenter", "FirebaseMessaging", AaDuplicateLiteral8, "NotificationManagerCompat"))
            {
                Add(Signal(DeviceId, Functionality, true, false));
            }

            if (scan.CodeContainsAny("identifierForVendor", "Settings.Secure.ANDROID_ID", "getAndroidId"))
            {
                Add(Signal(DeviceId, AnalyticsPurpose, true, false));
            }
        }

        private void AddMediaData(MobileProjectScan scan)
        {
            if (scan.CodeContainsAny("AVCaptureSession", "AVCaptureDevice", "UIImagePickerController", "CameraX", "CameraManager"))
            {
                Add(Signal(PhotosOrVideos, Functionality, true, false));
            }

            if (scan.CodeContainsAny("AVAudioRecorder", "AVAudioEngine", "AudioRecord", "MediaRecorder", "getUserMedia"))
            {
                Add(Signal(AudioData, Functionality, true, false));
            }

            if (scan.CodeContainsAny("PHPhotoLibrary", "PHPickerViewController", "MediaStore.Images", "PickVisualMedia"))
            {
                Add(Signal(PhotosOrVideos, Functionality, true, false));
            }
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
            DataCategoryDraft? existing = items.FirstOrDefault(existing =>
                string.Equals(existing.Category, category, StringComparison.Ordinal)
                && string.Equals(existing.Detail, detail, StringComparison.Ordinal));
            if (existing != null)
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

                foreach (string domain in manifest.GetStringArray("NSPrivacyTrackingDomains").Where(domain => !string.IsNullOrWhiteSpace(domain) && !TrackingDomains.Contains(domain)))
                {
                    TrackingDomains.Add(domain);
                }
            }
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
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false),
                        SharedSignal(DeviceId, AnalyticsPurpose, false),
                        SharedSignal(OtherDiagnosticData, AnalyticsPurpose, false)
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
                        SharedSignal(CrashData, Functionality, false),
                        SharedSignal(DeviceId, Functionality, false)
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
                        SharedSignal(CrashData, Functionality, false),
                        SharedSignal(OtherDiagnosticData, AnalyticsPurpose, false),
                        SharedSignal(DeviceId, AnalyticsPurpose, false)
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
                        SharedTrackingSignal(DeviceId, AnalyticsPurpose),
                        SharedTrackingSignal(AdvertisingId, AdvertisingPurpose),
                        SharedSignal(AdvertisingActivity, AnalyticsPurpose, false),
                        SharedSignal(CoarseLocation, AdvertisingPurpose, true)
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
                        SharedSignal(EmailAddress, Functionality, true),
                        SharedSignal(UserId, Functionality, true),
                        SharedTrackingSignal(DeviceId, AnalyticsPurpose),
                        SharedTrackingSignal(AdvertisingId, AdvertisingPurpose)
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
                        SharedSignal(EmailAddress, Functionality, true),
                        SharedSignal(ContactName, Functionality, true),
                        SharedSignal(UserId, Functionality, true)
                    }),
                new SdkRule(
                    "auth0",
                    AaDuplicateLiteral5,
                    new[] { AaDuplicateLiteral5, "com.auth0" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal(EmailAddress, Functionality, true),
                        SharedSignal(UserId, Functionality, true)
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
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false),
                        SharedSignal(DeviceId, AnalyticsPurpose, false)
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
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false),
                        SharedSignal(DeviceId, AnalyticsPurpose, false)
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
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false),
                        SharedSignal(DeviceId, AnalyticsPurpose, false)
                    }),
                new SdkRule(
                    "onesignal",
                    AaDuplicateLiteral8,
                    new[] { AaDuplicateLiteral8, "onesignal" },
                    false,
                    true,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal(DeviceId, Functionality, false),
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false)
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
                        SharedTrackingSignal(DeviceId, AnalyticsPurpose),
                        SharedTrackingSignal(AdvertisingId, AdvertisingPurpose),
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false)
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
                        SharedTrackingSignal(DeviceId, AnalyticsPurpose),
                        SharedTrackingSignal(AdvertisingId, AdvertisingPurpose)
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
                        SharedTrackingSignal(DeviceId, AnalyticsPurpose),
                        SharedSignal(ProductInteraction, AnalyticsPurpose, false)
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
                        SharedSignal(PaymentInfo, Functionality, true),
                        SharedSignal(PurchaseHistory, Functionality, true)
                    }),
                new SdkRule(
                    "braintree",
                    AaDuplicateLiteral6,
                    new[] { AaDuplicateLiteral6, "com.braintreepayments" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal(PaymentInfo, Functionality, true)
                    }),
                new SdkRule(
                    "paypal",
                    AaDuplicateLiteral7,
                    new[] { AaDuplicateLiteral7, "com.paypal" },
                    false,
                    false,
                    false,
                    () => new List<DataSignal>
                    {
                        SharedSignal(PaymentInfo, Functionality, true)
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
                        SharedSignal(PurchaseHistory, Functionality, true),
                        SharedSignal(UserId, AnalyticsPurpose, true)
                    })
            };

            return rules;
        }

        /// <summary>
        /// Builds a signal shared with a third-party SDK.
        /// </summary>
        /// <param name="labels">The category and detail names for both stores.</param>
        /// <param name="purpose">The purposes for both stores.</param>
        /// <param name="linkedToUser">Whether the data is linked to the user.</param>
        /// <returns>The signal.</returns>
        private static DataSignal SharedSignal(
            DataLabels labels,
            PurposeLabels purpose,
            bool linkedToUser)
        {
            DataSignal signal = Signal(labels, purpose, linkedToUser, false);
            signal.SharedWithThirdParties = true;
            return signal;
        }

        /// <summary>
        /// Builds a tracking signal shared with a third-party SDK.
        /// </summary>
        /// <param name="labels">The category and detail names for both stores.</param>
        /// <param name="purpose">The purposes for both stores.</param>
        /// <returns>The signal.</returns>
        private static DataSignal SharedTrackingSignal(
            DataLabels labels,
            PurposeLabels purpose)
        {
            DataSignal signal = SharedSignal(labels, purpose, true);
            signal.UsedForTracking = true;
            return signal;
        }

        /// <summary>
        /// Builds one signal.
        /// </summary>
        /// <param name="labels">The category and detail names for both stores.</param>
        /// <param name="purpose">The purposes for both stores.</param>
        /// <param name="linkedToUser">Whether the data is linked to the user.</param>
        /// <param name="tracking">Whether the data is used for tracking.</param>
        /// <returns>The signal.</returns>
        private static DataSignal Signal(
            DataLabels labels,
            PurposeLabels purpose,
            bool linkedToUser,
            bool tracking)
        {
            return new DataSignal
            {
                AppleCategory = labels.AppleCategory,
                AppleDetail = labels.AppleDetail,
                GoogleCategory = labels.GoogleCategory,
                GoogleDetail = labels.GoogleDetail,
                ApplePurpose = purpose.Apple,
                GooglePurpose = purpose.Google,
                LinkedToUser = linkedToUser,
                UsedForTracking = tracking,
                SharedWithThirdParties = false
            };
        }

        /// <summary>Equivalent store-specific labels for one kind of collected data.</summary>
        private sealed record DataLabels(string AppleCategory, string AppleDetail, string GoogleCategory, string GoogleDetail);

        /// <summary>Equivalent store-specific purposes for a data use.</summary>
        private sealed record PurposeLabels(string Apple, string Google);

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
            /// True when the SDK serves or measures advertising.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(5)]
            public bool Advertising { get; }

            /// <summary>
            /// True when the SDK reports analytics.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public bool Analytics { get; }

            /// <summary>
            /// True when the SDK reports crashes.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public bool CrashReporting { get; }

            /// <summary>
            /// The stable id.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Id { get; }

            /// <summary>
            /// The display name.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Name { get; }

            /// <summary>
            /// Builds the data signals of the SDK.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(6)]
            public Func<List<DataSignal>> SignalFactory { get; }

            /// <summary>
            /// The tokens that identify the SDK.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string[] Tokens { get; }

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

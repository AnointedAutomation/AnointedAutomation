// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Reports the Play Data safety form draft generated from the data inventory. Submitting the form happens in Play
    /// Console, so the control always needs human evidence.
    /// </summary>
    internal sealed class GoogleDataSafetyCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleDataSafetyCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-DATA-SAFETY";

        /// <summary>
        /// Emits the generated draft as evidence and the console steps as a checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "draft",
                Description = "Data safety draft: " + Inventory.Google.Count + " collected data type(s), "
                    + Inventory.GoogleShared.Count + " shared data type(s), "
                    + Inventory.Sdks.Count + " third-party SDK(s).",
                FilePath = null,
                line = 0
            });

            result.HumanEvidenceChecklist.Add("Review the generated Data safety draft and submit it in Play Console > App content.");
            result.HumanEvidenceChecklist.Add("Answer the security practices questions (encryption in transit, deletion request path) for the submitted form.");
            if (Inventory.Sdks.Count > 0)
            {
                result.HumanEvidenceChecklist.Add("Confirm every SDK's data collection is included, because Play holds the app owner responsible for SDK behaviour.");
            }
        }
    }

    /// <summary>
    /// Checks that the target API level meets the current Google Play requirement.
    /// </summary>
    internal sealed class GoogleTargetApiCollector : AppStoreCollector
    {
        private const string TargetSdkKey = "targetSdk";

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleTargetApiCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-TARGET-API";

        /// <summary>
        /// Reads the declared target SDK and compares it with the Play requirement.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            int? target = Scan.TargetSdkVersion();
            if (!target.HasValue)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The target API level could not be read from AndroidManifest.xml or the Gradle files.",
                    TargetSdkKey));
                return;
            }

            if (target.Value < AppStoreAuditor.RequiredTargetApiLevel)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "targetSdkVersion is " + target.Value + " but Google Play requires at least " + AppStoreAuditor.RequiredTargetApiLevel + ".",
                    TargetSdkKey));
                return;
            }

            result.status = ControlStatus.Pass;
            ScannedFile? source = Scan.FirstFileContaining(TargetSdkKey);
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "build",
                Description = "The app targets API level " + target.Value + ".",
                FilePath = source == null ? null : source.Path,
                line = source == null ? 0 : source.LineOf(TargetSdkKey)
            });
        }
    }

    /// <summary>
    /// Checks that every permission in AndroidManifest.xml is used, and flags restricted SMS, call-log, location and
    /// "all files" access.
    /// </summary>
    internal sealed class GooglePermissionsCollector : AppStoreCollector
    {
        private const string SmsManagerName = "SmsManager";
        private const string TelephonySmsName = "Telephony.Sms";

        /// <summary>
        /// The permissions that grant broad file access and need Play's all-files declaration.
        /// </summary>
        private static readonly string[] AllFilesPermissions = { "MANAGE_EXTERNAL_STORAGE" };

        /// <summary>
        /// The permissions Play restricts to exceptional use.
        /// </summary>
        private static readonly string[] RestrictedPermissions =
        {
            "READ_SMS", "SEND_SMS", "RECEIVE_SMS", "RECEIVE_MMS", "READ_CALL_LOG", "WRITE_CALL_LOG", "PROCESS_OUTGOING_CALLS"
        };

        /// <summary>
        /// The permissions that need a code use, with the tokens that show it.
        /// </summary>
        private static readonly Dictionary<string, string[]> SensitivePermissions = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["READ_SMS"] = new[] { SmsManagerName, TelephonySmsName, "content://sms" },
            ["SEND_SMS"] = new[] { SmsManagerName, TelephonySmsName, "sendTextMessage" },
            ["RECEIVE_SMS"] = new[] { SmsManagerName, TelephonySmsName, "SMS_RECEIVED" },
            ["RECEIVE_MMS"] = new[] { SmsManagerName, TelephonySmsName },
            ["READ_CALL_LOG"] = new[] { "CallLog" },
            ["WRITE_CALL_LOG"] = new[] { "CallLog" },
            ["PROCESS_OUTGOING_CALLS"] = new[] { "CallLog", "NEW_OUTGOING_CALL" },
            ["READ_CONTACTS"] = new[] { "ContactsContract" },
            ["WRITE_CONTACTS"] = new[] { "ContactsContract" },
            ["GET_ACCOUNTS"] = new[] { "AccountManager" },
            ["ACCESS_FINE_LOCATION"] = new[] { "FusedLocationProviderClient", "LocationManager", "getLastLocation", "requestLocationUpdates" },
            ["ACCESS_COARSE_LOCATION"] = new[] { "FusedLocationProviderClient", "LocationManager", "getLastLocation", "requestLocationUpdates" },
            ["ACCESS_BACKGROUND_LOCATION"] = new[] { "FusedLocationProviderClient", "LocationManager", "requestLocationUpdates" },
            ["CAMERA"] = new[] { "CameraX", "CameraManager", "android.hardware.camera" },
            ["RECORD_AUDIO"] = new[] { "AudioRecord", "MediaRecorder" },
            ["READ_CALENDAR"] = new[] { "CalendarContract" },
            ["WRITE_CALENDAR"] = new[] { "CalendarContract" },
            ["READ_MEDIA_IMAGES"] = new[] { "MediaStore.Images", "PickVisualMedia", "ACTION_PICK_IMAGES" },
            ["READ_MEDIA_VIDEO"] = new[] { "MediaStore.Video", "PickVisualMedia" },
            ["READ_EXTERNAL_STORAGE"] = new[] { "Environment.getExternalStorage", "MediaStore", "openInputStream" },
            ["WRITE_EXTERNAL_STORAGE"] = new[] { "Environment.getExternalStorage", "MediaStore" },
            ["POST_NOTIFICATIONS"] = new[] { "POST_NOTIFICATIONS", "NotificationManagerCompat" }
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GooglePermissionsCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-PERMISSIONS";

        /// <summary>
        /// Checks every declared sensitive permission for a code use and flags the restricted ones.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            List<string> permissions = AllPermissions();
            if (permissions.Count == 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "manifest",
                    Description = "The manifest declares no permission.",
                    FilePath = Scan.AndroidManifests[0].Path,
                    line = 0
                });
                return;
            }

            List<string> used = CheckPermissions(result, permissions);

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            if (used.Count > 0)
            {
                result.status = ControlStatus.NeedsHumanEvidence;
                foreach (string permission in used)
                {
                    result.HumanEvidenceChecklist.Add("Complete the Play Console declaration for " + permission + " and capture the required demo video if Play asks for one.");
                }

                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "manifest",
                    Description = "Sensitive permissions used by code: " + string.Join(", ", used) + ".",
                    FilePath = Scan.AndroidManifests[0].Path,
                    line = 0
                });
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "manifest",
                Description = "The manifest declares only ordinary permissions: " + string.Join(", ", permissions) + ".",
                FilePath = Scan.AndroidManifests[0].Path,
                line = 0
            });
        }

        /// <summary>
        /// Collects the declared permissions of every manifest without duplicates.
        /// </summary>
        /// <returns>The permission names.</returns>
        private List<string> AllPermissions()
        {
            List<string> permissions = new List<string>();
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                foreach (string permission in manifest.Permissions.Where(permission => !permissions.Contains(permission)))
                {
                    permissions.Add(permission);
                }
            }

            return permissions;
        }

        private List<string> CheckPermissions(ControlResult result, List<string> permissions)
        {
            HashSet<string> flagged = new HashSet<string>(StringComparer.Ordinal);
            foreach (string permission in permissions)
            {
                if (Array.IndexOf(RestrictedPermissions, permission) >= 0)
                {
                    flagged.Add(permission);
                    result.Findings.Add(At(
                        FindingSeverity.Critical,
                        "The manifest requests " + permission + ", which Google Play restricts to a narrow, justified use.",
                        permission));
                }
                else if (Array.IndexOf(AllFilesPermissions, permission) >= 0)
                {
                    flagged.Add(permission);
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The manifest requests MANAGE_EXTERNAL_STORAGE, which needs Play's all-files access declaration.",
                        permission));
                }
            }

            List<string> used = new List<string>();
            foreach (string permission in permissions)
            {
                string[]? tokens;
                if (!SensitivePermissions.TryGetValue(permission, out tokens) || tokens == null)
                {
                    continue;
                }

                if (Scan.CodeContainsAny(tokens))
                {
                    used.Add(permission);
                    continue;
                }

                if (!flagged.Contains(permission))
                {
                    flagged.Add(permission);
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The manifest requests " + permission + " but the code shows no use of it.",
                        permission));
                }
            }
            return used;
        }
    }

    /// <summary>
    /// Checks that background location is declared with the foreground service type and permission it needs.
    /// </summary>
    internal sealed class GoogleBackgroundLocationCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleBackgroundLocationCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-BACKGROUND-LOCATION";

        /// <summary>
        /// Requires the background permission, the location foreground service permission and a location service type.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            List<string> permissions = AllPermissions();
            if (!permissions.Contains("ACCESS_BACKGROUND_LOCATION"))
            {
                NotApplicable(result, "The manifest does not request background location.");
                return;
            }

            bool hasServicePermission = permissions.Contains("FOREGROUND_SERVICE_LOCATION");
            bool hasLocationService = false;
            string? serviceName = null;
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                AndroidService? service = manifest.Services.FirstOrDefault(service => HasType(service.ForegroundServiceType, "location"));
                if (service != null)
                {
                    hasLocationService = true;
                    serviceName = service.Name;
                }
            }

            if (!hasServicePermission)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "Background location is requested without the FOREGROUND_SERVICE_LOCATION permission.",
                    "ACCESS_BACKGROUND_LOCATION"));
            }

            if (!hasLocationService)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "Background location is requested but no service declares android:foregroundServiceType=\"location\".",
                    "ACCESS_BACKGROUND_LOCATION"));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            string backgroundLocationDescription = serviceName == null
                ? "Background location is served by a location service with the required declaration."
                : "Background location is served by " + serviceName + " with the required declaration.";

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "manifest",
                Description = backgroundLocationDescription,
                FilePath = Scan.AndroidManifests[0].Path,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the Play Console background location declaration and record the required video showing the feature.");
        }

        /// <summary>
        /// Collects the declared permissions of every manifest without duplicates.
        /// </summary>
        /// <returns>The permission names.</returns>
        private List<string> AllPermissions()
        {
            List<string> permissions = new List<string>();
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                foreach (string permission in manifest.Permissions.Where(permission => !permissions.Contains(permission)))
                {
                    permissions.Add(permission);
                }
            }

            return permissions;
        }

        /// <summary>
        /// Tells whether a comma separated foreground service type list contains a type.
        /// </summary>
        /// <param name="types">The declared types.</param>
        /// <param name="wanted">The type to look for.</param>
        /// <returns>True when the type is declared.</returns>
        private static bool HasType(string types, string wanted)
        {
            if (string.IsNullOrWhiteSpace(types))
            {
                return false;
            }

            return types.Split(',').Any(type => string.Equals(type.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Checks that foreground services declare their types and request the matching permissions.
    /// </summary>
    internal sealed class GoogleForegroundServiceCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleForegroundServiceCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-FOREGROUND-SERVICE";

        /// <summary>
        /// Requires a type on every service and a matching FOREGROUND_SERVICE_* permission.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            List<KeyValuePair<AndroidService, string>> services = new List<KeyValuePair<AndroidService, string>>();
            List<string> permissions = new List<string>();
            CollectServices(services, permissions);

            bool declaresForegroundPermission = permissions.Contains("FOREGROUND_SERVICE");
            if (services.Count == 0 && !declaresForegroundPermission)
            {
                NotApplicable(result, "The manifest declares no foreground service.");
                return;
            }

            CheckServiceDeclarations(result, services, permissions);

            if (declaresForegroundPermission && services.Count == 0 && Scan.CodeContains("startForeground"))
            {
                result.Findings.Add(At(
                    FindingSeverity.Medium,
                    "The code starts a foreground service but the manifest declares no service.",
                    "startForeground"));
            }

            CheckServiceTypes(result, services, permissions);

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "manifest",
                Description = "Every declared service carries a foreground service type with its matching permission.",
                FilePath = Scan.AndroidManifests[0].Path,
                line = 0
            });
        }

        private void CheckServiceDeclarations(ControlResult result, List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            bool declaresForegroundPermission = permissions.Contains("FOREGROUND_SERVICE");
            foreach (KeyValuePair<AndroidService, string> entry in services)
            {
                AndroidService service = entry.Key;
                if (string.IsNullOrWhiteSpace(service.ForegroundServiceType))
                {
                    result.Findings.Add(InFile(
                        entry.Value,
                        FindingSeverity.High,
                        "The service " + service.Name + " declares no android:foregroundServiceType."));
                }
                else if (!declaresForegroundPermission)
                {
                    result.Findings.Add(InFile(
                        entry.Value,
                        FindingSeverity.High,
                        "The service " + service.Name + " uses a foreground service type but the manifest does not request FOREGROUND_SERVICE."));
                }
            }
        }

        private void CheckServiceTypes(ControlResult result, List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            const string TypePrefix = "FOREGROUND_SERVICE_";
            foreach (string permission in permissions)
            {
                if (!permission.StartsWith(TypePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string type = permission.Substring(TypePrefix.Length);
                bool found = services.Any(entry => HasType(entry.Key.ForegroundServiceType, type));

                if (!found)
                {
                    result.Findings.Add(At(
                        FindingSeverity.Medium,
                        "The manifest requests " + permission + " but no service declares the " + type.ToLowerInvariant() + " type.",
                        permission));
                }
            }
        }

        private void CollectServices(List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                foreach (AndroidService service in manifest.Services)
                {
                    services.Add(new KeyValuePair<AndroidService, string>(service, manifest.Path));
                }

                foreach (string permission in manifest.Permissions.Where(permission => !permissions.Contains(permission)))
                {
                    permissions.Add(permission);
                }
            }
        }

        /// <summary>
        /// Tells whether a comma separated foreground service type list contains a type.
        /// </summary>
        /// <param name="types">The declared types.</param>
        /// <param name="wanted">The type to look for.</param>
        /// <returns>True when the type is declared.</returns>
        private static bool HasType(string types, string wanted)
        {
            if (string.IsNullOrWhiteSpace(types))
            {
                return false;
            }

            return types.Split(',').Any(type => string.Equals(type.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
        }
    }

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

    /// <summary>
    /// Checks that the Families policy flags are set when the app may target children.
    /// </summary>
    internal sealed class GoogleFamiliesCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the child-directed ad flag is set.
        /// </summary>
        private static readonly string[] ChildDirectedTokens =
        {
            "tagForChildDirectedTreatment", "setTagForChildDirectedTreatment", "ALLOW_KIDS_APPS"
        };

        /// <summary>
        /// The tokens that suggest the app may be used by children.
        /// </summary>
        private static readonly string[] ChildSignals =
        {
            "kids", "children", "childDirected", "tagForChildDirectedTreatment", "setTagForUnderAgeOfConsent",
            "targetAudience", "ALLOW_KIDS_APPS", "isChildDirected"
        };

        /// <summary>
        /// The tokens that show the under-age consent flag is set.
        /// </summary>
        private static readonly string[] UnderAgeTokens =
        {
            "tagForUnderAgeOfConsent", "setTagForUnderAgeOfConsent"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleFamiliesCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-FAMILIES";

        /// <summary>
        /// Requires both Families flags when the app may reach children.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            if (!Scan.ContainsAny(ChildSignals))
            {
                NotApplicable(result, "No signal that the app may target children was found.");
                return;
            }

            bool childDirected = Scan.ContainsAny(ChildDirectedTokens);
            bool underAge = Scan.ContainsAny(UnderAgeTokens);
            bool ads = Scan.ContainsAny("GoogleMobileAds", "AdView", "play-services-ads", "com.google.android.gms.ads");

            if (!childDirected)
            {
                result.Findings.Add(At(
                    ads ? FindingSeverity.Critical : FindingSeverity.High,
                    "The app may target children but does not set tagForChildDirectedTreatment on its ad requests.",
                    "kids"));
            }

            if (!underAge)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app may target children but does not set tagForUnderAgeOfConsent.",
                    "kids"));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            EvidenceItem adFlagsEvidence = new EvidenceItem
            {
                Kind = "source",
                Description = "The Families ad flags are set in code.",
                line = 0
            };

            ScannedFile? adFlagsFile = Scan.FirstCodeFileContainingAny(ChildDirectedTokens);
            if (adFlagsFile != null)
            {
                adFlagsEvidence.FilePath = adFlagsFile.Path;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(adFlagsEvidence);
            result.HumanEvidenceChecklist.Add("Complete the Play Console content rating questionnaire and the Designed for Families declaration.");
            result.HumanEvidenceChecklist.Add("Confirm the store listing and screenshots suit the declared audience.");
        }
    }

    /// <summary>
    /// Reports the Play Console listing metadata only a person can supply: the content rating questionnaire, store
    /// listing, screenshots, app access instructions and ads declaration.
    /// </summary>
    internal sealed class GoogleStoreListingCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleStoreListingCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-STORE-LISTING";

        /// <summary>
        /// Lists the console metadata a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "console",
                Description = "Play Console listing metadata is not stored in the repository and cannot be checked from code.",
                FilePath = null,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the Play Console content rating questionnaire.");
            result.HumanEvidenceChecklist.Add("Supply the store listing, screenshots and feature graphic for every required form factor.");
            result.HumanEvidenceChecklist.Add("Provide app access instructions and a demo account when the app requires sign-in.");
            result.HumanEvidenceChecklist.Add("Complete the ads declaration and confirm it matches what the app shows.");
        }
    }
}

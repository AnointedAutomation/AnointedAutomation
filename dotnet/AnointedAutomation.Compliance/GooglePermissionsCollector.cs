// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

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
}

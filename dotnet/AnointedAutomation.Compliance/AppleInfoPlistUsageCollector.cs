// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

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
                foreach (string key in rule.Keys.Where(key => Scan.HasPlistString(key)))
                {
                    hasKey = true;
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
}

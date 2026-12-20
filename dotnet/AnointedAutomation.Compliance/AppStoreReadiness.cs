// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The result of an app-store readiness audit: one <see cref="ComplianceRun"/> per store plus the Apple privacy
    /// label and Google Data safety drafts generated from the same scan. It is a readiness report, not an approval.
    /// </summary>
    public sealed class AppStoreReadiness
    {
        /// <summary>
        /// The Apple App Store run.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public ComplianceRun Apple { get; set; } = new ComplianceRun();

        /// <summary>
        /// The App Privacy nutrition label draft generated from the scan.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public ApplePrivacyLabelDraft ApplePrivacyLabel { get; set; } = new ApplePrivacyLabelDraft();

        /// <summary>
        /// The Google Play run.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public ComplianceRun Google { get; set; } = new ComplianceRun();

        /// <summary>
        /// The Play Data safety form draft generated from the scan.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public GoogleDataSafetyDraft GoogleDataSafety { get; set; } = new GoogleDataSafetyDraft();

        /// <summary>
        /// True when either store run has at least one failing control, which means the app is not ready to submit.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public bool HasFailures
        {
            get
            {
                return Apple.CountWithStatus(ControlStatus.Fail) > 0
                    || Google.CountWithStatus(ControlStatus.Fail) > 0;
            }
        }

        /// <summary>
        /// Throws when either run, either draft or a draft entry is missing or inconsistent.
        /// </summary>
        /// <exception cref="InvalidOperationException">The readiness result is not consistent.</exception>
        public void Validate()
        {
            if (Apple == null)
            {
                throw new InvalidOperationException("The readiness result has no Apple run.");
            }

            if (Google == null)
            {
                throw new InvalidOperationException("The readiness result has no Google run.");
            }

            if (ApplePrivacyLabel == null)
            {
                throw new InvalidOperationException("The readiness result has no Apple privacy label draft.");
            }

            if (GoogleDataSafety == null)
            {
                throw new InvalidOperationException("The readiness result has no Google Data safety draft.");
            }

            if (Apple.framework != ComplianceFramework.AppStores)
            {
                throw new InvalidOperationException("The Apple run is not an app-store run.");
            }

            if (Google.framework != ComplianceFramework.AppStores)
            {
                throw new InvalidOperationException("The Google run is not an app-store run.");
            }

            Apple.Validate();
            Google.Validate();

            for (int i = 0; i < ApplePrivacyLabel.DataCollected.Count; i++)
            {
                DataCategoryDraft item = ApplePrivacyLabel.DataCollected[i];
                if (item == null)
                {
                    throw new InvalidOperationException($"The Apple privacy label holds a null data type at index {i}.");
                }

                ValidateDraftItem(item, "Apple privacy label");
            }

            for (int i = 0; i < GoogleDataSafety.DataCollected.Count; i++)
            {
                DataCategoryDraft item = GoogleDataSafety.DataCollected[i];
                if (item == null)
                {
                    throw new InvalidOperationException($"The Google Data safety draft holds a null collected type at index {i}.");
                }

                ValidateDraftItem(item, "Google Data safety draft");
            }

            for (int i = 0; i < GoogleDataSafety.DataShared.Count; i++)
            {
                DataCategoryDraft item = GoogleDataSafety.DataShared[i];
                if (item == null)
                {
                    throw new InvalidOperationException($"The Google Data safety draft holds a null shared type at index {i}.");
                }

                ValidateDraftItem(item, "Google Data safety draft");
            }
        }

        /// <summary>
        /// Throws when a draft entry has no category or no purpose.
        /// </summary>
        /// <param name="item">The entry to check.</param>
        /// <param name="source">The draft the entry belongs to, for the message.</param>
        /// <exception cref="InvalidOperationException">The entry is not usable in a submission form.</exception>
        private static void ValidateDraftItem(DataCategoryDraft item, string source)
        {
            if (string.IsNullOrWhiteSpace(item.Category))
            {
                throw new InvalidOperationException($"The {source} has a data type with no category.");
            }

            if (string.IsNullOrWhiteSpace(item.Detail))
            {
                throw new InvalidOperationException($"The {source} has a data type with no detail.");
            }

            if (item.Purposes == null || item.Purposes.Count == 0)
            {
                throw new InvalidOperationException($"The {source} data type {item.Category} > {item.Detail} has no purposes.");
            }
        }
    }
}

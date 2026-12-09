// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for the paste-ready App Privacy label and Play Data safety drafts and the readiness result's validation.
    /// </summary>
    public class AppStoreDraftTests
    {
        /// <summary>
        /// The iOS gap fixture generates a paste-ready App Privacy draft. The text must open with the App Store Connect
        /// destination, say tracking is used, and name the advertising data with its purpose and tracking flag. An
        /// owner who pastes this into a worksheet must see the disclosures, not just a list of category names.
        /// </summary>
        [Fact]
        public void ApplePrivacyLabelDraft_ToPasteText_ListsTrackingAndAdvertising()
        {
            AppStoreReadiness readiness = Audit("apple-gaps");

            string text = readiness.ApplePrivacyLabel.ToPasteText();

            Assert.StartsWith("App Store Connect > App Privacy > Data Types", text);
            Assert.Contains("Tracking: Yes", text);
            Assert.Contains("Identifiers > Advertising Data", text);
            Assert.Contains("Used for tracking: Yes", text);
            Assert.Contains("Third-party SDKs: ", text);
        }

        /// <summary>
        /// The Android gap fixture generates a paste-ready Data safety draft with a collected section and a shared
        /// section, and the shared section names the advertising identifier its ad SDK receives. Without the shared
        /// section the owner would submit a form that hides third-party sharing.
        /// </summary>
        [Fact]
        public void GoogleDataSafetyDraft_ToPasteText_ListsCollectedAndShared()
        {
            AppStoreReadiness readiness = Audit("android-gaps");

            string text = readiness.GoogleDataSafety.ToPasteText();

            Assert.StartsWith("Play Console > App content > Data safety", text);
            Assert.Contains("Data collected:", text);
            Assert.Contains("Data shared:", text);
            Assert.Contains("Advertising ID", text);
            Assert.Contains("Google AdMob", text);
        }

        /// <summary>
        /// The clean iOS fixture generates a draft that says tracking is not used. A draft that always claims tracking
        /// would push an honest app owner into a false declaration, so the negative case has to be explicit.
        /// </summary>
        [Fact]
        public void ApplePrivacyLabelDraft_CleanFixture_SaysNoTracking()
        {
            string text = Audit("apple-clean").ApplePrivacyLabel.ToPasteText();

            Assert.Contains("Tracking: No", text);
            Assert.DoesNotContain("Advertising Data", text);
        }

        /// <summary>
        /// A readiness result whose Apple run belongs to another framework is submitted for validation and must be
        /// refused. Mixing a SOC 2 run into an app-store report would file unrelated controls under the store profiles.
        /// </summary>
        [Fact]
        public void ReadinessValidate_AppleRunWithAnotherFramework_Throws()
        {
            AppStoreReadiness readiness = Audit("apple-clean");
            readiness.Apple.framework = ComplianceFramework.Soc2;

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => readiness.Validate());

            Assert.Equal("The Apple run is not an app-store run.", exception.Message);
        }

        /// <summary>
        /// A draft holding a null data type is submitted for validation and must be refused with the index. A null row
        /// would crash the paste step after the report has already been declared valid.
        /// </summary>
        [Fact]
        public void ReadinessValidate_NullDraftItem_Throws()
        {
            AppStoreReadiness readiness = Audit("apple-clean");
            readiness.ApplePrivacyLabel.DataCollected.Add(NullArgument.Of<DataCategoryDraft>());

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => readiness.Validate());

            Assert.Contains("null data type", exception.Message);
        }

        /// <summary>
        /// A draft data type with no purpose is submitted for validation and must be refused, naming the type. Both
        /// store forms require a purpose for every data type, so an empty purpose list is not a submittable draft.
        /// </summary>
        [Fact]
        public void ReadinessValidate_DraftItemWithoutPurpose_Throws()
        {
            AppStoreReadiness readiness = Audit("apple-clean");
            readiness.ApplePrivacyLabel.DataCollected.Add(new DataCategoryDraft
            {
                Category = "Identifiers",
                Detail = "Device ID",
                Purposes = new List<string>()
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => readiness.Validate());

            Assert.Contains("has no purposes", exception.Message);
        }

        /// <summary>
        /// A readiness result with no Google draft is submitted for validation and must be refused. A report that lost
        /// half of its output would look complete in a folder while silently omitting the Play form.
        /// </summary>
        [Fact]
        public void ReadinessValidate_MissingGoogleDraft_Throws()
        {
            AppStoreReadiness readiness = Audit("android-clean");
            readiness.GoogleDataSafety = NullArgument.Of<GoogleDataSafetyDraft>();

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => readiness.Validate());

            Assert.Equal("The readiness result has no Google Data safety draft.", exception.Message);
        }

        /// <summary>
        /// A merged draft type keeps one row and combines purposes and flags instead of repeating the same data type
        /// once per SDK. This is what makes the pasted form match the console, which expects one answer per data type.
        /// </summary>
        [Fact]
        public void DataCategoryDraft_MergedSignals_KeepOneRowPerDataType()
        {
            AppStoreReadiness readiness = Audit("android-gaps");

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataCategoryDraft item in readiness.GoogleDataSafety.DataCollected)
            {
                string key = item.Category + " > " + item.Detail;
                Assert.True(seen.Add(key), "The Data safety draft repeats " + key + ".");
                Assert.NotEmpty(item.Purposes);
            }
        }

        /// <summary>
        /// Audits a fixture directory.
        /// </summary>
        /// <param name="name">The fixture directory name.</param>
        /// <returns>The readiness result.</returns>
        private static AppStoreReadiness Audit(string name)
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "appstore", name);
            Assert.True(Directory.Exists(root), "The fixture is missing: " + root);
            return AppStoreAuditor.Audit(new CollectorContext(root), "1.0.0");
        }
    }
}

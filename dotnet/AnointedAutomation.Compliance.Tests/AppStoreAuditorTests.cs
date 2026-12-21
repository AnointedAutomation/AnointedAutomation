// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Audits the fixture apps end to end: every known gap in the gap fixtures must be flagged, and neither clean
    /// fixture may contain a failing control.
    /// </summary>
    public class AppStoreAuditorTests : IDisposable
    {
        /// <summary>
        /// The throwaway roots this test class creates, removed when the class is disposed.
        /// </summary>
        private readonly List<string> TempRoots = new List<string>();

        /// <summary>
        /// The clean Android fixture must contain no failing control and must pass the checks it can prove: the
        /// current target API, ordinary permissions only, Play Billing for its subscription and both deletion paths.
        /// The Data safety form and the privacy policy stay human evidence, because nobody has opened the URL or
        /// submitted the form in this run.
        /// </summary>
        [Fact]
        public void Audit_AndroidClean_HasNoFailures()
        {
            AppStoreReadiness readiness = AuditFixture("android-clean");

            Assert.False(readiness.HasFailures);
            foreach (ControlResult control in readiness.Google.Controls)
            {
                Assert.NotEqual(ControlStatus.Fail, control.status);
                if (control.status == ControlStatus.Pass)
                {
                    Assert.Empty(control.Findings);
                }
            }

            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Google, "GOOGLE-TARGET-API").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Google, "GOOGLE-PERMISSIONS").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Google, "GOOGLE-PLAY-BILLING").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Google, "GOOGLE-ACCOUNT-DELETION").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(readiness.Google, "GOOGLE-DATA-SAFETY").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(readiness.Google, "APPSTORE-PRIVACY-POLICY").status);
        }

        /// <summary>
        /// The Android gap fixture is audited as Google. Each planted policy breach must fail: an old target API,
        /// restricted and unused permissions, background location without its service declaration, an untyped
        /// foreground service, sign-up without in-app and web deletion, digital goods outside Play Billing, Families
        /// flags missing for a children's app, no privacy policy and a shipped API key.
        /// </summary>
        /// <param name="controlId">The control that must fail.</param>
        [Theory]
        [InlineData("GOOGLE-TARGET-API")]
        [InlineData("GOOGLE-PERMISSIONS")]
        [InlineData("GOOGLE-BACKGROUND-LOCATION")]
        [InlineData("GOOGLE-FOREGROUND-SERVICE")]
        [InlineData("GOOGLE-ACCOUNT-DELETION")]
        [InlineData("GOOGLE-PLAY-BILLING")]
        [InlineData("GOOGLE-FAMILIES")]
        [InlineData("APPSTORE-PRIVACY-POLICY")]
        [InlineData("APPSTORE-SECRETS")]
        public void Audit_AndroidGaps_FlagsEachKnownGap(string controlId)
        {
            AppStoreReadiness readiness = AuditFixture("android-gaps");

            ControlResult control = FindControl(readiness.Google, controlId);

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
            Assert.True(readiness.HasFailures);
        }

        /// <summary>
        /// The Android gap fixture is checked for its console-only outputs. The Data safety form and the SDK
        /// inventory must be human evidence with a checklist, because the app owner submits both and a passing status
        /// would misrepresent work no person has done.
        /// </summary>
        [Fact]
        public void Audit_AndroidGaps_MarksDataSafetyAndSdkInventoryAsHumanEvidence()
        {
            AppStoreReadiness readiness = AuditFixture("android-gaps");

            ControlResult dataSafety = FindControl(readiness.Google, "GOOGLE-DATA-SAFETY");
            ControlResult sdk = FindControl(readiness.Google, "APPSTORE-SDK-INVENTORY");
            ControlResult listing = FindControl(readiness.Google, "GOOGLE-STORE-LISTING");

            Assert.Equal(ControlStatus.NeedsHumanEvidence, dataSafety.status);
            Assert.NotEmpty(dataSafety.HumanEvidenceChecklist);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, sdk.status);
            Assert.NotEmpty(sdk.HumanEvidenceChecklist);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, listing.status);
            Assert.Contains(listing.HumanEvidenceChecklist, item => item.Contains("content rating", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(listing.HumanEvidenceChecklist, item => item.Contains("ads declaration", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The clean iOS fixture must contain no failing control, no finding on a passing control and no run that
        /// reports a failure. This is the false-positive guard: the auditor must let a correctly declared app through,
        /// with console-only items left as human evidence rather than invented failures.
        /// </summary>
        [Fact]
        public void Audit_AppleClean_HasNoFailures()
        {
            AppStoreReadiness readiness = AuditFixture("apple-clean");

            Assert.False(readiness.HasFailures);
            foreach (ControlResult control in readiness.Apple.Controls)
            {
                Assert.NotEqual(ControlStatus.Fail, control.status);
                if (control.status == ControlStatus.Pass)
                {
                    Assert.Empty(control.Findings);
                    Assert.Empty(control.HumanEvidenceChecklist);
                }
            }

            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Apple, "APPLE-PRIVACY-MANIFEST").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Apple, "APPLE-INFO-PLIST-USAGE").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Apple, "APPLE-IN-APP-PURCHASE").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Apple, "APPLE-ATS").status);
            Assert.Equal(ControlStatus.Pass, FindControl(readiness.Apple, "APPLE-ACCOUNT-DELETION").status);
            Assert.Equal(ControlStatus.NotApplicable, FindControl(readiness.Apple, "APPLE-ATT").status);
            Assert.Equal(ControlStatus.NotApplicable, FindControl(readiness.Apple, "APPLE-SIGN-IN-WITH-APPLE").status);
        }

        /// <summary>
        /// The clean iOS fixture uses Sign in with Apple and no advertising SDK. Its label must not claim tracking,
        /// yet it must still declare the account data the login collects, so the draft is neither alarming nor empty.
        /// </summary>
        [Fact]
        public void Audit_AppleClean_LabelHasAccountDataWithoutTracking()
        {
            AppStoreReadiness readiness = AuditFixture("apple-clean");

            Assert.False(readiness.ApplePrivacyLabel.tracking);
            Assert.NotEmpty(readiness.ApplePrivacyLabel.DataCollected);
            Assert.Contains(readiness.ApplePrivacyLabel.DataCollected, item => string.Equals(item.Detail, "Email Address", StringComparison.Ordinal));
        }

        /// <summary>
        /// The iOS gap fixture holds an ad SDK and reads the advertising identifier. The generated App Privacy draft
        /// must say tracking is used and must list advertising data, and the Data safety draft must mark that data as
        /// shared with third parties. A draft that ignores an ad SDK would let the owner submit a false label.
        /// </summary>
        [Fact]
        public void Audit_AppleGaps_DraftsDeclareTrackingAndSharing()
        {
            AppStoreReadiness readiness = AuditFixture("apple-gaps");

            Assert.True(readiness.ApplePrivacyLabel.tracking);
            Assert.Contains(readiness.ApplePrivacyLabel.DataCollected, item => string.Equals(item.Detail, "Advertising Data", StringComparison.Ordinal));
            Assert.Contains("Google AdMob", readiness.ApplePrivacyLabel.ThirdPartySdks);
            Assert.NotEmpty(readiness.GoogleDataSafety.DataShared);
        }

        /// <summary>
        /// The iOS gap fixture is audited as Apple. Each deliberately planted gap must come back as a failing control,
        /// so a real gap cannot be hidden behind a passing report: an app that ships an undeclared privacy manifest,
        /// silent tracking, missing purpose strings, private APIs, arbitrary HTTP, outside payments, no deletion path,
        /// no Sign in with Apple, no privacy policy and a secret in the bundle must not look ready.
        /// </summary>
        /// <param name="controlId">The control that must fail.</param>
        [Theory]
        [InlineData("APPLE-PRIVACY-MANIFEST")]
        [InlineData("APPLE-ATT")]
        [InlineData("APPLE-ACCOUNT-DELETION")]
        [InlineData("APPLE-SIGN-IN-WITH-APPLE")]
        [InlineData("APPLE-IN-APP-PURCHASE")]
        [InlineData("APPLE-INFO-PLIST-USAGE")]
        [InlineData("APPLE-PRIVATE-APIS")]
        [InlineData("APPLE-ATS")]
        [InlineData("APPSTORE-PRIVACY-POLICY")]
        [InlineData("APPSTORE-SECRETS")]
        public void Audit_AppleGaps_FlagsEachKnownGap(string controlId)
        {
            AppStoreReadiness readiness = AuditFixture("apple-gaps");

            ControlResult control = FindControl(readiness.Apple, controlId);

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
            Assert.True(readiness.HasFailures);
        }

        /// <summary>
        /// The iOS-only fixture is audited with both profiles. The Google run must report every control as not
        /// applicable, with the reason in evidence, so an Android policy can never be failed or passed against a
        /// checkout that holds no Android app.
        /// </summary>
        [Fact]
        public void Audit_AppleGaps_GoogleProfileIsNotApplicable()
        {
            AppStoreReadiness readiness = AuditFixture("apple-gaps");

            Assert.NotEmpty(readiness.Google.Controls);
            foreach (ControlResult control in readiness.Google.Controls)
            {
                Assert.Equal(ControlStatus.NotApplicable, control.status);
                Assert.Empty(control.Findings);
                Assert.NotEmpty(control.Evidence);
            }

            Assert.False(readiness.Google.CountWithStatus(ControlStatus.Fail) > 0);
        }

        /// <summary>
        /// The iOS gap fixture is checked for the two outputs that can only be finished in a store console. The privacy
        /// label and the SDK disclosure must be human evidence with a checklist, never a pass, because code cannot
        /// submit them and a pass would tell the owner work is done that nobody has done.
        /// </summary>
        [Fact]
        public void Audit_AppleGaps_MarksConsoleOnlyControlsAsHumanEvidence()
        {
            AppStoreReadiness readiness = AuditFixture("apple-gaps");

            ControlResult label = FindControl(readiness.Apple, "APPLE-PRIVACY-LABEL");
            ControlResult sdk = FindControl(readiness.Apple, "APPSTORE-SDK-INVENTORY");
            ControlResult metadata = FindControl(readiness.Apple, "APPLE-REVIEW-METADATA");

            Assert.Equal(ControlStatus.NeedsHumanEvidence, label.status);
            Assert.NotEmpty(label.HumanEvidenceChecklist);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, sdk.status);
            Assert.NotEmpty(sdk.HumanEvidenceChecklist);
            Assert.Contains(sdk.Evidence, item => string.Equals(item.Kind, "sdk", StringComparison.Ordinal));
            Assert.Equal(ControlStatus.NeedsHumanEvidence, metadata.status);
            Assert.Contains(metadata.HumanEvidenceChecklist, item => item.Contains("age rating", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(metadata.HumanEvidenceChecklist, item => item.Contains("screenshots", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// A fixture with a tracking SDK, the tracking purpose string and an explicit authorization request must pass
        /// the ATT control. This proves the check does not simply fail every app that mentions tracking; it accepts the
        /// documented compliant pattern, which is the only way the control is useful.
        /// </summary>
        [Fact]
        public void Audit_AttPassesWithPurposeStringAndAuthorizationRequest()
        {
            string root = NewTempRoot();
            string app = Path.Combine(root, "App");
            Directory.CreateDirectory(app);
            File.WriteAllText(Path.Combine(app, "Info.plist"), InfoPlist("NSUserTrackingUsageDescription", "Used to show relevant ads."));
            File.WriteAllText(Path.Combine(app, "Ads.swift"), "import AppTrackingTransparency\nATTrackingManager.requestTrackingAuthorization { _ in }\nlet id = ASIdentifierManager.shared().advertisingIdentifier\n");

            AppStoreReadiness readiness = AppStoreAuditor.Audit(new CollectorContext(root), "1.0.0");

            ControlResult att = FindControl(readiness.Apple, "APPLE-ATT");
            Assert.Equal(ControlStatus.Pass, att.status);
            Assert.Contains(att.Evidence, item => string.Equals(item.Kind, "info-plist", StringComparison.Ordinal));
        }

        /// <summary>
        /// The auditor is called without a checkout, without a tool version and with a blank tool version. Each call
        /// must be refused before any file is read, naming the bad input, so an audit can never be attributed to no
        /// tool or started from no path.
        /// </summary>
        [Fact]
        public void Audit_MissingInputs_AreRefused()
        {
            CollectorContext context = new CollectorContext(NewTempRoot());

            Assert.Equal("context", Assert.Throws<ArgumentNullException>(
                () => AppStoreAuditor.Audit(NullArgument.Of<CollectorContext>(), "1.0.0")).ParamName);
            Assert.Equal("toolVersion", Assert.Throws<ArgumentNullException>(
                () => AppStoreAuditor.Audit(context, NullArgument.Of<string>())).ParamName);
            Assert.Equal("toolVersion", Assert.Throws<ArgumentOutOfRangeException>(
                () => AppStoreAuditor.Audit(context, "  ")).ParamName);
        }

        /// <summary>
        /// Both runs must carry the app-store framework, the tool version they were given and a stable id, and the
        /// result must survive JSON round-tripping. A run that loses its framework or id cannot be filed as an audit
        /// record or combined with another scan.
        /// </summary>
        [Fact]
        public void Audit_RunsCarryFrameworkVersionAndIdAndRoundTrip()
        {
            AppStoreReadiness readiness = AuditFixture("apple-gaps");

            Assert.Equal(ComplianceFramework.AppStores, readiness.Apple.framework);
            Assert.Equal(ComplianceFramework.AppStores, readiness.Google.framework);
            Assert.Equal("1.0.0", readiness.Apple.ToolVersion);
            Assert.Equal("appstore-apple", readiness.Apple.Id);
            Assert.Equal("appstore-google", readiness.Google.Id);

            ComplianceRun apple = ComplianceJson.Deserialize(ComplianceJson.Serialize(readiness.Apple));
            ComplianceRun google = ComplianceJson.Deserialize(ComplianceJson.Serialize(readiness.Google));

            Assert.Equal("appstore-apple", apple.Id);
            Assert.Equal("appstore-google", google.Id);
            Assert.Equal(readiness.Apple.Controls.Count, apple.Controls.Count);
            Assert.Equal(readiness.Google.Controls.Count, google.Controls.Count);
            readiness.Validate();
        }

        /// <summary>
        /// The catalog knows both profiles, every control has a unique id within its store, and each store's run has
        /// exactly the controls its profile lists. A duplicated or missing id would make two requirements share one
        /// verdict in the report.
        /// </summary>
        [Fact]
        public void Catalog_HasEveryProfileControlExactlyOnce()
        {
            AppStoreReadiness readiness = AuditFixture("apple-clean");

            Assert.Equal(AppStoreControlCatalog.For(AppStoreProfile.Apple).Count, readiness.Apple.Controls.Count);
            Assert.Equal(AppStoreControlCatalog.For(AppStoreProfile.Google).Count, readiness.Google.Controls.Count);

            HashSet<string> apple = new HashSet<string>(StringComparer.Ordinal);
            foreach (AppStoreControlDefinition definition in AppStoreControlCatalog.For(AppStoreProfile.Apple))
            {
                Assert.True(apple.Add(definition.Id), "Apple control " + definition.Id + " is listed twice.");
            }

            HashSet<string> google = new HashSet<string>(StringComparer.Ordinal);
            foreach (AppStoreControlDefinition definition in AppStoreControlCatalog.For(AppStoreProfile.Google))
            {
                Assert.True(google.Add(definition.Id), "Google control " + definition.Id + " is listed twice.");
            }

            Assert.Equal(AppStoreProfile.Unknown, (AppStoreProfile)0);
        }

        /// <summary>
        /// Removes every throwaway root this class created.
        /// </summary>
        public void Dispose()
        {
            foreach (string root in TempRoots)
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Audits one fixture directory.
        /// </summary>
        /// <param name="name">The fixture directory name.</param>
        /// <returns>The readiness result.</returns>
        private static AppStoreReadiness AuditFixture(string name)
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "appstore", name);
            Assert.True(Directory.Exists(root), "The fixture is missing: " + root);
            return AppStoreAuditor.Audit(new CollectorContext(root), "1.0.0");
        }

        /// <summary>
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        private static ControlResult FindControl(ComplianceRun run, string controlId)
        {
            foreach (ControlResult control in run.Controls)
            {
                if (string.Equals(control.ControlId, controlId, StringComparison.Ordinal))
                {
                    return control;
                }
            }

            throw new InvalidOperationException("The run has no control " + controlId + ".");
        }

        /// <summary>
        /// Builds a minimal XML Info.plist with one string key.
        /// </summary>
        /// <param name="key">The key to add.</param>
        /// <param name="value">The value to add.</param>
        /// <returns>The plist text.</returns>
        private static string InfoPlist(string key, string value)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
                + "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
                + "<plist version=\"1.0\">\n<dict>\n"
                + "  <key>" + key + "</key>\n  <string>" + value + "</string>\n"
                + "</dict>\n</plist>\n";
        }

        /// <summary>
        /// Creates a unique throwaway root and remembers it for cleanup.
        /// </summary>
        /// <returns>The root path.</returns>
        private string NewTempRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "aa-appstore-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            TempRoots.Add(root);
            return root;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One control in the app-store audit catalog: what it checks, which store it belongs to and how to fix it.
    /// </summary>
    public sealed class AppStoreControlDefinition
    {
        /// <summary>
        /// The stable id of the control, which is also the rule id of its findings.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// True when the control always needs a person to submit or attest something in the store console.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public bool NeedsHumanEvidence { get; set; }

        /// <summary>
        /// The store the control belongs to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public AppStoreProfile profile { get; set; }

        /// <summary>
        /// What the owner must change when the control fails.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The published requirement the control maps to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// The catalog of every app-store control the auditor can report, shared by the code, <c>controls.yaml</c> and
    /// <c>SKILL.md</c> so a control id can never mean one thing in the skill and another in the run.
    /// </summary>
    public static class AppStoreControlCatalog
    {
        /// <summary>
        /// Every control in catalog order: the Apple profile first, then Google.
        /// </summary>
        public static IReadOnlyList<AppStoreControlDefinition> All { get; } = Build();

        /// <summary>
        /// Finds a control by its id.
        /// </summary>
        /// <param name="controlId">The id to look for.</param>
        /// <returns>The definition, or null when no control carries that id.</returns>
        public static AppStoreControlDefinition? Find(string controlId)
        {
            foreach (AppStoreControlDefinition definition in All)
            {
                if (string.Equals(definition.Id, controlId, StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a control by its id in one store, which matters for the shared controls that appear in both stores.
        /// </summary>
        /// <param name="controlId">The id to look for.</param>
        /// <param name="profile">The store to look in.</param>
        /// <returns>The definition, or null when that store has no control with that id.</returns>
        public static AppStoreControlDefinition? Find(string controlId, AppStoreProfile profile)
        {
            foreach (AppStoreControlDefinition definition in All)
            {
                if (string.Equals(definition.Id, controlId, StringComparison.Ordinal) && definition.profile == profile)
                {
                    return definition;
                }
            }

            return null;
        }

        /// <summary>
        /// Lists the controls of one store, in catalog order.
        /// </summary>
        /// <param name="profile">The store to list.</param>
        /// <returns>The controls of that store.</returns>
        public static IReadOnlyList<AppStoreControlDefinition> For(AppStoreProfile profile)
        {
            List<AppStoreControlDefinition> controls = new List<AppStoreControlDefinition>();
            foreach (AppStoreControlDefinition definition in All)
            {
                if (definition.profile == profile)
                {
                    controls.Add(definition);
                }
            }

            return controls;
        }

        /// <summary>
        /// Builds the catalog.
        /// </summary>
        /// <returns>Every control definition.</returns>
        private static List<AppStoreControlDefinition> Build()
        {
            return new List<AppStoreControlDefinition>
            {
                Control(
                    "APPLE-PRIVACY-MANIFEST",
                    AppStoreProfile.Apple,
                    "PrivacyInfo.xcprivacy is present and matches the required-reason APIs the code uses",
                    "App Store Review Guidelines 5.1.1 and Apple's privacy manifest requirement",
                    "Add PrivacyInfo.xcprivacy and declare every required-reason API category the app uses with an allowed reason code."),
                Control(
                    "APPLE-PRIVACY-LABEL",
                    AppStoreProfile.Apple,
                    "An App Privacy nutrition label draft is generated from the data the code collects",
                    "App Store Review Guidelines 5.1.1 and App Privacy details on the App Store",
                    "Review the generated draft against the app's real data collection and submit it in App Store Connect.",
                    true),
                Control(
                    "APPLE-ATT",
                    AppStoreProfile.Apple,
                    "The App Tracking Transparency prompt is requested before any tracking or IDFA use",
                    "App Store Review Guidelines 5.1.2",
                    "Add NSUserTrackingUsageDescription and call ATTrackingManager.requestTrackingAuthorization before any tracking identifier is read."),
                Control(
                    "APPLE-ACCOUNT-DELETION",
                    AppStoreProfile.Apple,
                    "The app lets a signed-up user delete their account in the app",
                    "App Store Review Guidelines 5.1.1(v)",
                    "Add an in-app account deletion path that deletes the account and its data, not only a sign-out action."),
                Control(
                    "APPLE-SIGN-IN-WITH-APPLE",
                    AppStoreProfile.Apple,
                    "Sign in with Apple is offered when other third-party logins are",
                    "App Store Review Guidelines 4.8",
                    "Add Sign in with Apple beside every other third-party login, or remove the other logins."),
                Control(
                    "APPLE-IN-APP-PURCHASE",
                    AppStoreProfile.Apple,
                    "Digital goods use in-app purchase and no outside payment links are offered",
                    "App Store Review Guidelines 3.1.1",
                    "Sell digital goods through StoreKit and remove external checkout links or payment SDKs from the app."),
                Control(
                    "APPLE-INFO-PLIST-USAGE",
                    AppStoreProfile.Apple,
                    "Info.plist carries a usage-description string for every permission the app requests",
                    "App Store Review Guidelines 5.1.1 and Apple's protected resource requirements",
                    "Add a purpose string for every permission-gated API the code calls; Apple rejects a missing or blank purpose string."),
                Control(
                    "APPLE-REVIEW-METADATA",
                    AppStoreProfile.Apple,
                    "Age rating, screenshots and review notes are supplied in App Store Connect",
                    "App Store Connect app information and App Review",
                    "Complete the age rating, screenshots, review notes and demo account in App Store Connect; code cannot supply them.",
                    true),
                Control(
                    "APPLE-PRIVATE-APIS",
                    AppStoreProfile.Apple,
                    "The app does not use private APIs or private frameworks",
                    "App Store Review Guidelines 2.5.1",
                    "Replace the private API or private framework with a public API, or remove the feature."),
                Control(
                    "APPLE-ATS",
                    AppStoreProfile.Apple,
                    "App Transport Security exceptions are explicit and justified",
                    "App Store Review Guidelines 5.1.1 and Apple's ATS requirements",
                    "Remove NSAllowsArbitraryLoads, scope any exception to the domains that need it and justify each exception in the review notes."),
                Control(
                    "GOOGLE-DATA-SAFETY",
                    AppStoreProfile.Google,
                    "A Play Data safety form draft is generated from the data the code collects and the SDKs it ships",
                    "Google Play Data safety section",
                    "Review the generated draft and submit the Data safety form in Play Console.",
                    true),
                Control(
                    "GOOGLE-TARGET-API",
                    AppStoreProfile.Google,
                    "The target API level meets the current Google Play requirement",
                    "Google Play target API level requirement",
                    "Raise targetSdkVersion to the level Google Play currently requires and retest on that Android version."),
                Control(
                    "GOOGLE-PERMISSIONS",
                    AppStoreProfile.Google,
                    "Every permission in AndroidManifest.xml is used and justified",
                    "Google Play permissions and sensitive APIs policy",
                    "Remove permissions the app does not use; keep only the minimum set and complete the Play Console declaration."),
                Control(
                    "GOOGLE-BACKGROUND-LOCATION",
                    AppStoreProfile.Google,
                    "Background location is declared with the foreground service type it needs",
                    "Google Play background location policy",
                    "Declare ACCESS_BACKGROUND_LOCATION, FOREGROUND_SERVICE_LOCATION and a location foreground service type, and record the Play Console justification."),
                Control(
                    "GOOGLE-FOREGROUND-SERVICE",
                    AppStoreProfile.Google,
                    "Foreground services declare their types and matching permissions",
                    "Google Play foreground service requirements",
                    "Declare android:foregroundServiceType on every foreground service and request the matching FOREGROUND_SERVICE_* permission."),
                Control(
                    "GOOGLE-ACCOUNT-DELETION",
                    AppStoreProfile.Google,
                    "The app offers in-app account deletion and a web deletion link when it offers sign-up",
                    "Google Play account deletion requirement",
                    "Add in-app deletion and a public web page that lets users request deletion of their account and data."),
                Control(
                    "GOOGLE-PLAY-BILLING",
                    AppStoreProfile.Google,
                    "Digital goods use Google Play Billing and no outside payment path is offered",
                    "Google Play Payments policy",
                    "Sell digital goods through Play Billing and remove external payment SDKs or checkout links for those goods."),
                Control(
                    "GOOGLE-FAMILIES",
                    AppStoreProfile.Google,
                    "Families policy flags are set when the app may target children",
                    "Google Play Families policy",
                    "Set tagForChildDirectedTreatment and tagForUnderAgeOfConsent where children may use the app, and complete the Families declaration."),
                Control(
                    "GOOGLE-STORE-LISTING",
                    AppStoreProfile.Google,
                    "Content rating, store listing and app access declarations are supplied in Play Console",
                    "Google Play store listing and content rating requirements",
                    "Complete the content rating questionnaire, store listing, screenshots, app access instructions and ads declaration in Play Console; code cannot supply them.",
                    true),
                Control(
                    "APPSTORE-PRIVACY-POLICY",
                    AppStoreProfile.Apple,
                    "A privacy policy URL is present in the app's code or configuration",
                    "App Store Review Guidelines 5.1.1 and Google Play privacy policy requirement",
                    "Add a privacy policy URL to the app's settings or configuration and enter the same URL in the store console."),
                Control(
                    "APPSTORE-PRIVACY-POLICY",
                    AppStoreProfile.Google,
                    "A privacy policy URL is present in the app's code or configuration",
                    "App Store Review Guidelines 5.1.1 and Google Play privacy policy requirement",
                    "Add a privacy policy URL to the app's settings or configuration and enter the same URL in the store console."),
                Control(
                    "APPSTORE-SECRETS",
                    AppStoreProfile.Apple,
                    "No secrets are shipped in the app bundle",
                    "App Store Review Guidelines 5.1.1 and Google Play user data policy",
                    "Move the secret to a server, revoke the exposed key and remove it from the app and its history."),
                Control(
                    "APPSTORE-SECRETS",
                    AppStoreProfile.Google,
                    "No secrets are shipped in the app bundle",
                    "App Store Review Guidelines 5.1.1 and Google Play user data policy",
                    "Move the secret to a server, revoke the exposed key and remove it from the app and its history."),
                Control(
                    "APPSTORE-SDK-INVENTORY",
                    AppStoreProfile.Apple,
                    "Every third-party SDK and its data collection is inventoried and disclosed",
                    "App Store Review Guidelines 5.1.1 and Google Play Data safety SDK disclosure",
                    "List each SDK and its data collection in the App Privacy label and Data safety form.",
                    true),
                Control(
                    "APPSTORE-SDK-INVENTORY",
                    AppStoreProfile.Google,
                    "Every third-party SDK and its data collection is inventoried and disclosed",
                    "App Store Review Guidelines 5.1.1 and Google Play Data safety SDK disclosure",
                    "List each SDK and its data collection in the App Privacy label and Data safety form.",
                    true)
            };
        }

        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="profile">The store.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The published requirement.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs console evidence.</param>
        /// <returns>The definition.</returns>
        private static AppStoreControlDefinition Control(
            string id,
            AppStoreProfile profile,
            string title,
            string requirement,
            string remediation,
            bool needsHumanEvidence = false)
        {
            return new AppStoreControlDefinition
            {
                Id = id,
                profile = profile,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }
}

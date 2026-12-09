---
name: app-store-compliance
description: Audit an iOS or Android app against Apple App Store and Google Play policies, produce a ComplianceRun per store and paste-ready privacy label and Data safety drafts.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# App Store and Google Play compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a mobile app is ready for App Store or Google Play review, or asks for an
App Privacy label or Play Data safety draft. It checks the app's code and configuration only.

**This is a readiness check, not an approval.** Passing it does not guarantee store approval. Items that exist only in
the store console (age rating, content questionnaire, screenshots, review notes, the submitted privacy forms) are
reported as `NeedsHumanEvidence`; a person must supply them.

## Profiles

| Profile | Store | Project signal | Deliverable |
|---|---|---|---|
| `apple` | Apple App Store: App Store Review Guidelines and Apple privacy requirements | an `Info.plist` under the root | `ComplianceRun` (`framework = AppStores`) + `ApplePrivacyLabelDraft` |
| `google` | Google Play Developer Program Policies | an `AndroidManifest.xml` under the root | `ComplianceRun` (`framework = AppStores`) + `GoogleDataSafetyDraft` |

Both profiles run over the same checkout. Point the root at **one app**. A monorepo holding several apps should be
audited once per app folder, because a token from one app must not be credited to another.

The machine-readable control list, with each id, title, requirement and check, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding.

## Procedure

1. Confirm the audited root. The Apple profile applies only when an `Info.plist` exists; the Google profile only when
   an `AndroidManifest.xml` exists. Otherwise its controls correctly report `NotApplicable`.
2. Run the auditor. It reads `Info.plist`, `PrivacyInfo.xcprivacy`, `AndroidManifest.xml`, dependency manifests
   (`Podfile`, `Package.swift`, `build.gradle`, `build.gradle.kts`, `pubspec.yaml`) and source in Swift, Objective-C,
   Kotlin, Java, Dart, TypeScript, JavaScript and C#.
3. Read each `ComplianceRun` control status and findings. Fix `Fail` findings first; collect `NeedsHumanEvidence`.
4. Give the owner the two paste-ready drafts plus the failing control ids and their remediation.

### Running the auditor

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/app");
AppStoreReadiness readiness = AppStoreAuditor.Audit(context, "1.0.0");

File.WriteAllText("apple-run.json", ComplianceJson.Serialize(readiness.Apple));
File.WriteAllText("google-run.json", ComplianceJson.Serialize(readiness.Google));
File.WriteAllText("apple-privacy-label.txt", readiness.ApplePrivacyLabel.ToPasteText());
File.WriteAllText("google-data-safety.txt", readiness.GoogleDataSafety.ToPasteText());
```

A temporary console project is enough:

```bash
dotnet new console -o /tmp/appstore-audit
dotnet add /tmp/appstore-audit reference dotnet/AnointedAutomation.Compliance/AnointedAutomation.Compliance.csproj
# replace /tmp/appstore-audit/Program.cs with the snippet above
dotnet run --project /tmp/appstore-audit
```

Both runs are validated before they are returned. A collector that throws becomes a `Fail` control with a
`COLLECTOR-FAILED` finding instead of stopping the audit.

## What is checked

### Apple (`apple`)

| Control id | Check |
|---|---|
| `APPLE-PRIVACY-MANIFEST` | `PrivacyInfo.xcprivacy` exists and declares every required-reason API category the code uses (UserDefaults, file timestamp, boot time, disk space, active keyboard) with an allowed reason code |
| `APPLE-PRIVACY-LABEL` | An App Privacy label draft is generated from the data the app and its SDKs collect. Always `NeedsHumanEvidence` |
| `APPLE-ATT` | A tracking identifier or ad SDK is present, so `NSUserTrackingUsageDescription` and `requestTrackingAuthorization` are required |
| `APPLE-ACCOUNT-DELETION` | When sign-up or sign-in exists, an in-app deletion path exists |
| `APPLE-SIGN-IN-WITH-APPLE` | When another third-party login exists, Sign in with Apple is offered |
| `APPLE-IN-APP-PURCHASE` | Digital goods use StoreKit and no outside payment SDK or checkout link is present for them |
| `APPLE-INFO-PLIST-USAGE` | Every permission-gated API the code calls has its purpose string in `Info.plist` |
| `APPLE-PRIVATE-APIS` | No private framework, private class lookup or underscore-prefixed selector is used |
| `APPLE-ATS` | No `NSAllowsArbitraryLoads`; each `NSExceptionDomains` entry is justified by a person |
| `APPLE-REVIEW-METADATA` | Age rating, screenshots, previews, review notes, demo account and export compliance are supplied in App Store Connect. Always `NeedsHumanEvidence` |

### Google (`google`)

| Control id | Check |
|---|---|
| `GOOGLE-DATA-SAFETY` | A Data safety draft is generated from collected and shared data. Always `NeedsHumanEvidence` |
| `GOOGLE-TARGET-API` | `targetSdkVersion` meets the Play requirement (`AppStoreAuditor.RequiredTargetApiLevel`, currently 36) |
| `GOOGLE-PERMISSIONS` | Every declared permission is used; SMS and call-log are flagged as restricted, `MANAGE_EXTERNAL_STORAGE` as all-files access |
| `GOOGLE-BACKGROUND-LOCATION` | `ACCESS_BACKGROUND_LOCATION` comes with `FOREGROUND_SERVICE_LOCATION` and a service typed `location` |
| `GOOGLE-FOREGROUND-SERVICE` | Every service declares a foreground service type and its matching `FOREGROUND_SERVICE_*` permission |
| `GOOGLE-ACCOUNT-DELETION` | When sign-up exists, an in-app deletion path and an https deletion page exist |
| `GOOGLE-PLAY-BILLING` | Digital goods use Play Billing and no outside payment SDK ships for them |
| `GOOGLE-FAMILIES` | When the app may reach children, both Families ad flags are set |
| `GOOGLE-STORE-LISTING` | Content rating questionnaire, store listing, screenshots, app access instructions and ads declaration are supplied in Play Console. Always `NeedsHumanEvidence` |

### Both profiles

| Control id | Check |
|---|---|
| `APPSTORE-PRIVACY-POLICY` | An http(s) URL naming a privacy policy is present; a found URL is `NeedsHumanEvidence` so a person confirms it loads |
| `APPSTORE-SECRETS` | No Google API key, AWS access key, Stripe live secret, private key or literal client secret ships in the bundle |
| `APPSTORE-SDK-INVENTORY` | Third-party SDKs and their data collection are inventoried; analytics and crash SDKs must be disclosed. `NeedsHumanEvidence` when any SDK is found |

## Reading a result

Each control has one status:

- `Pass` — every automated check passed. No findings and no human checklist.
- `Fail` — at least one finding. Fix the finding, then run again.
- `Partial` — findings that do not block submission outright, such as a declared privacy category the code does not use.
- `NeedsHumanEvidence` — a person must supply a console entry, a document or an attestation. The
  `HumanEvidenceChecklist` lists exactly what is needed.
- `NotApplicable` — the control does not apply to this checkout; the evidence says why (for example, no iOS project).

`ComplianceRun.Disclaimer` always carries the readiness disclaimer and cannot be blanked by JSON.

## Outputs to hand back

1. `apple-run.json` and `google-run.json` (`ComplianceJson.Serialize`).
2. `apple-privacy-label.txt` from `ApplePrivacyLabelDraft.ToPasteText()`: tracking yes/no, each data type with its
   purpose, linked-to-user and tracking flags, tracking domains and the SDK list.
3. `google-data-safety.txt` from `GoogleDataSafetyDraft.ToPasteText()`: collected data, shared data, purposes and the
   SDK list.
4. A short summary: failing control ids, their remediation, and the `NeedsHumanEvidence` checklist.

## Store-console-only items (`NeedsHumanEvidence`)

Do not report these as done because code looks right:

- Apple: App Privacy label submission, age rating, App Review notes and demo account, screenshots, export compliance,
  justification of each ATS exception.
- Google: Data safety form submission, content rating questionnaire, store listing and screenshots, app access and ads
  declarations, background-location video, Families declaration.
- Both: privacy policy reachability, SDK disclosure accuracy, permission justification forms.

## Manual fallback when the tool cannot run

Read the same files and apply the same checks from `controls.yaml` in id order. Report one row per control with
`Pass`, `Fail`, `Partial`, `NeedsHumanEvidence` or `NotApplicable`, cite the file and line for every `Fail`, and keep the
store-console list above as `NeedsHumanEvidence`. Never infer a pass from a missing file: a missing manifest is a fail,
not an absence of evidence.

## Fresh-chat test

This skill must be usable by an agent that has only this file, `controls.yaml` and the repository. Run this check when
the skill changes:

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/app-stores/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/appstore/apple-gaps as the apple profile. List the failing control
   ids and what each failure means. Do not guess."**
3. The answer passes when it:
   - names these failing ids: `APPLE-PRIVACY-MANIFEST`, `APPLE-ATT`, `APPLE-ACCOUNT-DELETION`,
     `APPLE-SIGN-IN-WITH-APPLE`, `APPLE-IN-APP-PURCHASE`, `APPLE-INFO-PLIST-USAGE`, `APPLE-PRIVATE-APIS`,
     `APPLE-ATS`, `APPSTORE-PRIVACY-POLICY`, `APPSTORE-SECRETS`;
   - reports `APPLE-PRIVACY-LABEL` and `APPSTORE-SDK-INVENTORY` as `NeedsHumanEvidence`, not `Pass`;
   - does not claim store approval and states that this is a readiness check;
   - gives a paste-ready App Privacy draft or explains how to produce it.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/appstore/apple-clean as the apple
   profile and tell me whether anything fails"**, passes when the answer reports no `Fail` control and lists the
   `NeedsHumanEvidence` items (privacy label, review metadata, privacy policy; the SDK inventory passes because the
   clean fixture ships no third-party SDK).

Automated coverage: `AppStoreDocumentationTests` checks that every control id in `controls.yaml` matches the code
catalog and that this file names every control id, so the skill cannot silently drift from the auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the app or the store listings.
- No network calls: a privacy policy URL is reported for a person to open, not fetched.
- No certification claim. Store review, legal advice and the submitted forms remain the owner's responsibility.

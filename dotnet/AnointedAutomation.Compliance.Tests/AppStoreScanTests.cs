// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for the internals the app-store collectors rely on: extension search, text reading, plist and manifest
    /// parsing, target API discovery and the SDK/data inventory.
    /// </summary>
    public class AppStoreScanTests : IDisposable
    {
        /// <summary>
        /// The throwaway checkout every test builds.
        /// </summary>
        private readonly string Root;

        /// <summary>
        /// Creates a unique empty checkout.
        /// </summary>
        public AppStoreScanTests()
        {
            Root = Path.Combine(Path.GetTempPath(), "aa-appstore-scan-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        /// <summary>
        /// A malformed Android manifest is returned empty rather than throwing. A build that is temporarily broken must
        /// still produce a report that says which declarations are missing.
        /// </summary>
        [Fact]
        public void AndroidManifestDocument_Malformed_IsEmpty()
        {
            AndroidManifestDocument document = AndroidManifestDocument.Load("AndroidManifest.xml", "<manifest><application>");

            Assert.Empty(document.Permissions);
            Assert.Empty(document.Services);
            Assert.Null(document.TargetSdkVersion);
        }

        /// <summary>
        /// An Android manifest is parsed into short permission names, services with their foreground types, metadata
        /// and the target SDK. Every Google control reads these fields, so losing the namespace prefix or a service
        /// attribute would turn a real declaration into a false failure.
        /// </summary>
        [Fact]
        public void AndroidManifestDocument_ParsesPermissionsServicesMetadataAndTarget()
        {
            string manifest = "<?xml version=\"1.0\"?><manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">"
                + "<uses-sdk android:targetSdkVersion=\"36\" />"
                + "<uses-permission android:name=\"android.permission.ACCESS_FINE_LOCATION\" />"
                + "<application>"
                + "<service android:name=\".Sync\" android:foregroundServiceType=\"dataSync\" />"
                + "<meta-data android:name=\"flag\" android:value=\"true\" />"
                + "</application></manifest>";

            AndroidManifestDocument document = AndroidManifestDocument.Load("AndroidManifest.xml", manifest);

            Assert.Equal(36, document.TargetSdkVersion);
            Assert.Equal(new[] { "ACCESS_FINE_LOCATION" }, document.Permissions);
            Assert.Single(document.Services);
            Assert.Equal("dataSync", document.Services[0].ForegroundServiceType);
            Assert.Single(document.MetaData);
        }

        /// <summary>
        /// The collector factory refuses a profile that is not a store, naming the argument. An unknown profile has no
        /// control list, and returning an empty list would produce a clean-looking run that checked nothing.
        /// </summary>
        [Fact]
        public void CollectorFactory_UnknownProfile_Throws()
        {
            MobileProjectScan scan = MobileProjectScan.Load(new CollectorContext(Root));
            StoreDataInventory inventory = StoreDataInventory.Build(scan);

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => AppStoreCollectorFactory.Create(AppStoreProfile.Unknown, scan, inventory));

            Assert.Equal("profile", exception.ParamName);
        }

        /// <summary>
        /// Removes the throwaway checkout.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// A checkout holds Swift files at the root, in a nested folder and inside node_modules. The extension search
        /// returns only the two project files, so generated dependency code can never supply the evidence for an app
        /// check or slow the audit down.
        /// </summary>
        [Fact]
        public void FindFilesWithExtensions_SkipsGeneratedFoldersAndMatchesCase()
        {
            File.WriteAllText(Path.Combine(Root, "App.swift"), "// app");
            Directory.CreateDirectory(Path.Combine(Root, "Sources"));
            File.WriteAllText(Path.Combine(Root, "Sources", "View.SWIFT"), "// view");
            Directory.CreateDirectory(Path.Combine(Root, "node_modules", "package"));
            File.WriteAllText(Path.Combine(Root, "node_modules", "package", "Dep.swift"), "// dep");

            IReadOnlyList<string> matches = new CollectorContext(Root).FindFilesWithExtensions("swift");

            Assert.Equal(2, matches.Count);
            Assert.Contains("App.swift", matches);
            Assert.Contains("Sources/View.SWIFT", matches);
        }

        /// <summary>
        /// A malformed plist and a binary plist are both loaded as empty documents instead of throwing. A broken or
        /// compiled plist is a finding for the control, never a crash that ends the whole audit.
        /// </summary>
        [Fact]
        public void PlistDocument_MalformedOrBinary_IsEmpty()
        {
            Assert.Empty(PlistDocument.Load("Info.plist", "<plist><dict><key>broken").Keys);
            Assert.Empty(PlistDocument.Load("Info.plist", "bplist00\u0001\u0002").Keys);
        }

        /// <summary>
        /// An Info.plist-shaped document is parsed down to nested dictionaries, string arrays and booleans. The Apple
        /// checks depend on this nesting for ATS exceptions and privacy manifest arrays, so a flat reader would silently
        /// miss every exception.
        /// </summary>
        [Fact]
        public void PlistDocument_ReadsNestedDictionaryArrayAndBoolean()
        {
            string plist = "<?xml version=\"1.0\"?><plist><dict>"
                + "<key>NSPrivacyTracking</key><true/>"
                + "<key>NSPrivacyTrackingDomains</key><array><string>ads.example.com</string></array>"
                + "<key>NSAppTransportSecurity</key><dict><key>NSAllowsArbitraryLoads</key><false/>"
                + "<key>NSExceptionDomains</key><dict><key>api.example.com</key><dict/></dict></dict>"
                + "</dict></plist>";

            PlistDocument document = PlistDocument.Load("Info.plist", plist);
            PlistDocument ats = Assert.IsType<PlistDocument>(document.GetDictionary("NSAppTransportSecurity"));
            PlistDocument exceptionDomains = Assert.IsType<PlistDocument>(ats.GetDictionary("NSExceptionDomains"));

            Assert.True(document.GetBoolean("NSPrivacyTracking"));
            Assert.Equal(new[] { "ads.example.com" }, document.GetStringArray("NSPrivacyTrackingDomains"));
            Assert.False(ats.GetBoolean("NSAllowsArbitraryLoads"));
            Assert.Contains("api.example.com", exceptionDomains.Keys);
        }

        /// <summary>
        /// A project shipping an ad SDK and reading the advertising identifier produces an inventory that detects the
        /// SDK, marks tracking, lists advertising data in the Apple draft and marks the same data as shared in the
        /// Google draft. Those three facts drive the label, the Data safety form and the ATT check.
        /// </summary>
        [Fact]
        public void StoreDataInventory_DetectsAdSdkAndTracking()
        {
            File.WriteAllText(Path.Combine(Root, "build.gradle"), "implementation 'com.google.android.gms:play-services-ads:23.5.0'");
            File.WriteAllText(Path.Combine(Root, "Ads.swift"), "let id = ASIdentifierManager.shared().advertisingIdentifier");

            MobileProjectScan scan = MobileProjectScan.Load(new CollectorContext(Root));
            StoreDataInventory inventory = StoreDataInventory.Build(scan);

            Assert.Contains(inventory.Sdks, sdk => string.Equals(sdk.Id, "admob", StringComparison.Ordinal) && sdk.Advertising);
            Assert.True(inventory.Tracking);
            Assert.Contains(inventory.Apple, item => string.Equals(item.Detail, "Advertising Data", StringComparison.Ordinal));
            Assert.Contains(inventory.GoogleShared, item => string.Equals(item.Detail, "Advertising ID", StringComparison.Ordinal));
        }

        /// <summary>
        /// Two declarations disagree about the target SDK: the manifest says 36 and the Gradle file says 33. The scan
        /// reports 36, the highest declaration, so a modern manifest is not dragged down by a stale Gradle line. The
        /// separate Gradle-only case proves the fallback still reads a project that declares the level only in Gradle.
        /// </summary>
        [Fact]
        public void TargetSdkVersion_ReadsManifestGradleAndTakesTheHighest()
        {
            Directory.CreateDirectory(Path.Combine(Root, "app", "src", "main"));
            File.WriteAllText(
                Path.Combine(Root, "app", "src", "main", "AndroidManifest.xml"),
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><uses-sdk android:targetSdkVersion=\"36\" /></manifest>");
            File.WriteAllText(Path.Combine(Root, "app", "build.gradle"), "android { defaultConfig { targetSdk 33 } }");

            MobileProjectScan scan = MobileProjectScan.Load(new CollectorContext(Root));
            Assert.Equal(36, scan.TargetSdkVersion());

            File.WriteAllText(
                Path.Combine(Root, "app", "src", "main", "AndroidManifest.xml"),
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"></manifest>");
            MobileProjectScan gradleOnly = MobileProjectScan.Load(new CollectorContext(Root));
            Assert.Equal(33, gradleOnly.TargetSdkVersion());
        }

        /// <summary>
        /// A text file under the checkout is read, while the same content reached by a parent-directory escape or by an
        /// absolute path outside the root is refused. An audit must only quote files the reviewer can open inside the
        /// repository it was pointed at.
        /// </summary>
        [Fact]
        public void TryReadTextFile_ReadsInsideRootAndRefusesOutside()
        {
            File.WriteAllText(Path.Combine(Root, "Inside.txt"), "inside");
            string outside = Path.Combine(Path.GetTempPath(), "aa-appstore-outside-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "outside");
            try
            {
                CollectorContext context = new CollectorContext(Root);

                string text;
                Assert.True(context.TryReadTextFile("Inside.txt", out text));
                Assert.Equal("inside", text);
                Assert.False(context.TryReadTextFile("../" + Path.GetFileName(outside), out text));
                Assert.Equal(string.Empty, text);
                Assert.False(context.TryReadTextFile(outside, out text));
            }
            finally
            {
                File.Delete(outside);
            }
        }
    }
}

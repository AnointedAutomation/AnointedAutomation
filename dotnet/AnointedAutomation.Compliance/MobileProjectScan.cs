// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// The one scan both store profiles share: the text files, the parsed Apple property lists and the parsed Android
    /// manifests. Reading the checkout once keeps the Apple and Google runs looking at exactly the same code.
    /// </summary>
    internal sealed class MobileProjectScan : ProjectScan
    {
        /// <summary>
        /// The extensions counted as source files, so a manifest or a document cannot be mistaken for a permission use.
        /// </summary>
        private static readonly string[] CodeExtensions = { ".swift", ".m", ".mm", ".h", ".kt", ".java", ".dart", ".ts", ".tsx", ".js", ".jsx", ".cs" };

        /// <summary>
        /// The names of files that declare dependencies, including ones whose extension is also source.
        /// </summary>
        private static readonly string[] DependencyNames =
        {
            "Podfile", "Podfile.lock", "Package.swift", "Package.resolved", "Cartfile", "build.gradle", "build.gradle.kts",
            "pubspec.yaml", "pubspec.lock", "libs.versions.toml", "gradle.properties"
        };

        /// <summary>
        /// The extensions read from the checkout.
        /// </summary>
        private static readonly string[] ScannedExtensions =
        {
            ".swift", ".m", ".mm", ".h", ".kt", ".java", ".gradle", ".kts", ".xml", ".plist", ".xcprivacy",
            ".entitlements", ".pbxproj", ".podspec", ".json", ".toml", ".properties", ".yaml", ".yml", ".md", ".txt",
            ".dart", ".ts", ".tsx", ".js", ".jsx", ".cs"
        };

        /// <summary>
        /// The additional files read by name, because they carry dependency or configuration declarations without a
        /// useful extension.
        /// </summary>
        private static readonly string[] ScannedNames = { "Podfile", "Package.resolved", "Cartfile" };

        /// <summary>
        /// Creates a scan.
        /// </summary>
        /// <param name="context">The checkout the files were read from.</param>
        /// <param name="files">The files that were read.</param>
        /// <param name="infoPlists">The parsed Info.plist files.</param>
        /// <param name="privacyManifests">The parsed PrivacyInfo.xcprivacy files.</param>
        /// <param name="androidManifests">The parsed Android manifests.</param>
        private MobileProjectScan(
            CollectorContext context,
            IReadOnlyList<ScannedFile> files,
            IReadOnlyList<PlistDocument> infoPlists,
            IReadOnlyList<PlistDocument> privacyManifests,
            IReadOnlyList<AndroidManifestDocument> androidManifests)
        {
            Context = context;
            Files = files;
            InfoPlists = infoPlists;
            PrivacyManifests = privacyManifests;
            AndroidManifests = androidManifests;
        }

        /// <summary>
        /// The parsed Android manifests.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<AndroidManifestDocument> AndroidManifests { get; }

        /// <summary>
        /// The checkout that was scanned.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public CollectorContext Context { get; }

        /// <summary>
        /// Every file that was read.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<ScannedFile> Files { get; }

        /// <summary>
        /// True when the checkout holds an Android app, recognised by an AndroidManifest.xml.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool HasAndroidProject => AndroidManifests.Count > 0;

        /// <summary>
        /// True when the checkout holds an Apple app, recognised by an Info.plist.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool HasAppleProject => InfoPlists.Count > 0;

        /// <summary>
        /// The parsed Info.plist files.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<PlistDocument> InfoPlists { get; }

        /// <summary>
        /// The parsed PrivacyInfo.xcprivacy files.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<PlistDocument> PrivacyManifests { get; }

        /// <summary>
        /// Tells whether any source code file contains a token, ignoring manifests and documents.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs in code.</returns>
        public bool CodeContains(string token)
        {
            return FirstCodeFileContaining(token) != null;
        }

        /// <summary>
        /// Tells whether any source code file contains one of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs in code.</returns>
        public bool CodeContainsAny(params string[] tokens)
        {
            return tokens.Any(token => CodeContains(token));
        }

        /// <summary>
        /// Lists the source code files.
        /// </summary>
        /// <returns>The files whose extension is a code extension.</returns>
        public IEnumerable<ScannedFile> CodeFiles()
        {
            foreach (ScannedFile file in Files)
            {
                string extension = Path.GetExtension(file.Path);
                if (CodeExtensions.Any(candidate => string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase)))
                {
                    yield return file;
                }
            }
        }

        /// <summary>
        /// Tells whether any scanned file, including manifests and dependencies, contains a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs.</returns>
        public bool Contains(string token)
        {
            return FirstFileContaining(token) != null;
        }

        /// <summary>
        /// Tells whether any of the tokens occurs.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs.</returns>
        public bool ContainsAny(params string[] tokens)
        {
            return FirstFileContainingAny(tokens) != null;
        }

        /// <summary>
        /// Lists the files that declare dependencies.
        /// </summary>
        /// <returns>The dependency files.</returns>
        public IEnumerable<ScannedFile> DependencyFiles()
        {
            foreach (ScannedFile file in Files)
            {
                string name = Path.GetFileName(file.Path);
                if (DependencyNames.Any(candidate => string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase)))
                {
                    yield return file;
                }
            }
        }

        /// <summary>
        /// Finds the first source code file containing a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no code file contains the token.</returns>
        public ScannedFile? FirstCodeFileContaining(string token)
        {
            return CodeFiles().FirstOrDefault(file => file.Contains(token));
        }

        /// <summary>
        /// Finds the first source code file containing any of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The file, or null when no code file contains a token.</returns>
        public ScannedFile? FirstCodeFileContainingAny(params string[] tokens)
        {
            foreach (string token in tokens)
            {
                ScannedFile? file = FirstCodeFileContaining(token);
                if (file != null)
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first file containing a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no file contains the token.</returns>
        public override ScannedFile? FirstFileContaining(string token)
        {
            return Files.FirstOrDefault(file => file.Contains(token));
        }

        /// <summary>
        /// Finds the first file containing any of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The file, or null when no file contains a token.</returns>
        public ScannedFile? FirstFileContainingAny(params string[] tokens)
        {
            foreach (string token in tokens)
            {
                ScannedFile? file = FirstFileContaining(token);
                if (file != null)
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Tells whether an Info.plist carries a key with a non-blank value.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>True when any plist carries the key with a non-blank value.</returns>
        public bool HasPlistString(string key)
        {
            foreach (PlistDocument plist in InfoPlists)
            {
                string? value = plist.GetString(key);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Loads and parses the checkout once.
        /// </summary>
        /// <param name="context">The checkout to scan.</param>
        /// <returns>The scan.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The checkout has more files than <see cref="ScanOptions.MaxScannedFiles"/> allows.</exception>
        public static MobileProjectScan Load(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            List<string> paths = new List<string>();
            paths.AddRange(context.FindFilesWithExtensions(ScannedExtensions));
            paths.AddRange(context.FindFiles(ScannedNames));

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<ScannedFile> files = new List<ScannedFile>();
            foreach (string path in paths)
            {
                if (!seen.Add(path))
                {
                    continue;
                }

                if (seen.Count > context.Options.MaxScannedFiles)
                {
                    throw ScanLimit.Exceeded(context);
                }

                if (context.IsScannable(path))
                {
                    files.Add(new ScannedFile(path, context));
                }
            }

            List<PlistDocument> infoPlists = new List<PlistDocument>();
            List<PlistDocument> privacyManifests = new List<PlistDocument>();
            List<AndroidManifestDocument> androidManifests = new List<AndroidManifestDocument>();
            foreach (ScannedFile file in files)
            {
                string name = Path.GetFileName(file.Path);
                if (name.Equals("Info.plist", StringComparison.OrdinalIgnoreCase))
                {
                    infoPlists.Add(PlistDocument.Load(file.Path, file.Text));
                }
                else if (name.Equals("PrivacyInfo.xcprivacy", StringComparison.OrdinalIgnoreCase))
                {
                    privacyManifests.Add(PlistDocument.Load(file.Path, file.Text));
                }
                else if (name.Equals("AndroidManifest.xml", StringComparison.OrdinalIgnoreCase))
                {
                    androidManifests.Add(AndroidManifestDocument.Load(file.Path, file.Text));
                }
            }

            return new MobileProjectScan(context, files, infoPlists, privacyManifests, androidManifests);
        }

        /// <summary>
        /// Reads the first non-blank string value of an Info.plist key.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The value, or null when no plist carries a non-blank value.</returns>
        public string? PlistString(string key)
        {
            foreach (PlistDocument plist in InfoPlists)
            {
                string? value = plist.GetString(key);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }

        /// <summary>
        /// Reads the highest target SDK version declared in the manifests or the Gradle files.
        /// </summary>
        /// <returns>The target SDK version, or null when no declaration could be read.</returns>
        public int? TargetSdkVersion()
        {
            int? target = null;
            foreach (int? version in AndroidManifests.Select(manifest => manifest.TargetSdkVersion))
            {
                if (version.HasValue && (!target.HasValue || version.Value > target.Value))
                {
                    target = version;
                }
            }

            Regex equals = new Regex(@"targetSdk(?:Version)?\s*=\s*[""']?(\d+)", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));
            Regex spaced = new Regex(@"targetSdk(?:Version)?\s+(\d+)", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));
            foreach (string content in DependencyFiles().Select(file => file.Text))
            {
                foreach (Match match in equals.ReadMatches(content))
                {
                    target = Higher(target, match);
                }

                foreach (Match match in spaced.ReadMatches(content))
                {
                    target = Higher(target, match);
                }
            }

            return target;
        }

        /// <summary>
        /// Returns the larger of the current target and a captured version.
        /// </summary>
        /// <param name="current">The current target, or null.</param>
        /// <param name="match">The match whose first group is the version.</param>
        /// <returns>The larger target.</returns>
        private static int? Higher(int? current, Match match)
        {
            int value;
            if (!int.TryParse(match.Groups[1].Value, out value))
            {
                return current;
            }

            return !current.HasValue || value > current.Value ? value : current;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One text file read from the checkout, with the tokens a collector looks for.
    /// </summary>
    internal sealed class ScannedFile
    {

        /// <summary>
        /// The checkout the text is read from on demand, or null when the text was given.
        /// </summary>
        private readonly CollectorContext? context;

        /// <summary>
        /// The text given at creation, or null when it is read on demand.
        /// </summary>
        private readonly string? fixedText;
        /// <summary>
        /// Creates a scanned file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="text">The text of the file.</param>
        public ScannedFile(string path, string text)
        {
            Path = path;
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            fixedText = text;
        }

        /// <summary>
        /// Creates a scanned file whose text is read on demand through the checkout's bounded text cache, so a scan of
        /// a large checkout holds paths, not every file, in memory.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="context">The checkout the file is read from.</param>
        public ScannedFile(string path, CollectorContext context)
        {
            Path = path;
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            this.context = context;
        }

        /// <summary>
        /// The repository relative path of the file.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// The text of the file, read on demand when it was not given.
        /// </summary>
        /// <exception cref="UnreadableFileException">The read failed: the reader logs why and lists the path in
        /// <see cref="ScanScope.UnreadableFiles"/>, and the collector fails rather than scanning empty text.</exception>
        public string Text
        {
            get
            {
                if (fixedText != null)
                {
                    return fixedText;
                }

                if (context == null)
                {
                    throw new InvalidOperationException("The scanned file '" + Path + "' has neither text nor a checkout to read it from.");
                }

                return context.ReadScannedText(Path);
            }
        }

        /// <summary>
        /// Tells whether the text contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs.</returns>
        public bool Contains(string token)
        {
            return Text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Finds the one based line of the first occurrence of a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The one based line, or 0 when the token is absent.</returns>
        public int LineOf(string token)
        {
            string text = Text;
            int index = text.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return 0;
            }

            int line = 1;
            for (int i = 0; i < index; i++)
            {
                if (text[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }

        /// <summary>
        /// Finds the line of the first token that occurs in the file.
        /// </summary>
        /// <param name="tokens">The tokens to look for, in order.</param>
        /// <returns>The one based line of the first token found, or 0 when none occurs.</returns>
        public int LineOfAny(params string[] tokens)
        {
            int line = 0;
            foreach (string token in tokens)
            {
                int candidate = LineOf(token);
                if (candidate > 0 && (line == 0 || candidate < line))
                {
                    line = candidate;
                }
            }

            return line;
        }
    }

    /// <summary>
    /// A parsed property list. The reader keeps only what the audit needs, so it works on XML plists and reports an
    /// unreadable or binary plist as an empty document instead of failing the run.
    /// </summary>
    internal sealed class PlistDocument
    {
        /// <summary>
        /// The entries of the root dictionary.
        /// </summary>
        private readonly Dictionary<string, XElement> Entries;

        /// <summary>
        /// Creates a document over parsed entries.
        /// </summary>
        /// <param name="path">The repository relative path of the plist.</param>
        /// <param name="entries">The root dictionary entries.</param>
        private PlistDocument(string path, Dictionary<string, XElement> entries)
        {
            Path = path;
            Entries = entries;
        }

        /// <summary>
        /// The keys of the root dictionary, in document order.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Keys
        {
            get
            {
                List<string> keys = new List<string>(Entries.Keys);
                return keys;
            }
        }

        /// <summary>
        /// The repository relative path of the plist.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }

        /// <summary>
        /// Reads a boolean value.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The value, or null when the key is absent or is not a boolean.</returns>
        public bool? GetBoolean(string key)
        {
            if (!Entries.TryGetValue(key, out XElement? element))
            {
                return null;
            }

            if (string.Equals(element.Name.LocalName, "true", StringComparison.Ordinal))
            {
                return true;
            }

            if (string.Equals(element.Name.LocalName, "false", StringComparison.Ordinal))
            {
                return false;
            }

            return null;
        }

        /// <summary>
        /// Reads a nested dictionary.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The nested document, or null when the key is absent or is not a dictionary.</returns>
        public PlistDocument? GetDictionary(string key)
        {
            if (Entries.TryGetValue(key, out XElement? element) && string.Equals(element.Name.LocalName, "dict", StringComparison.Ordinal))
            {
                return new PlistDocument(Path, ReadEntries(element));
            }

            return null;
        }

        /// <summary>
        /// Reads an array of dictionaries.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The dictionaries, or an empty list when the key is absent or holds no dictionaries.</returns>
        public IReadOnlyList<PlistDocument> GetDictionaryArray(string key)
        {
            List<PlistDocument> values = new List<PlistDocument>();
            if (!Entries.TryGetValue(key, out XElement? element) || !string.Equals(element.Name.LocalName, "array", StringComparison.Ordinal))
            {
                return values;
            }

            foreach (XElement child in element.Elements())
            {
                if (string.Equals(child.Name.LocalName, "dict", StringComparison.Ordinal))
                {
                    values.Add(new PlistDocument(Path, ReadEntries(child)));
                }
            }

            return values;
        }

        /// <summary>
        /// Reads a string value.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The value, or null when the key is absent or is not a string.</returns>
        public string? GetString(string key)
        {
            if (Entries.TryGetValue(key, out XElement? element) && string.Equals(element.Name.LocalName, "string", StringComparison.Ordinal))
            {
                return element.Value;
            }

            return null;
        }

        /// <summary>
        /// Reads a string array.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <returns>The strings, or an empty list when the key is absent or is not an array of strings.</returns>
        public IReadOnlyList<string> GetStringArray(string key)
        {
            List<string> values = new List<string>();
            if (!Entries.TryGetValue(key, out XElement? element) || !string.Equals(element.Name.LocalName, "array", StringComparison.Ordinal))
            {
                return values;
            }

            foreach (XElement child in element.Elements())
            {
                if (string.Equals(child.Name.LocalName, "string", StringComparison.Ordinal))
                {
                    values.Add(child.Value);
                }
            }

            return values;
        }

        /// <summary>
        /// Tells whether the root dictionary has a key.
        /// </summary>
        /// <param name="key">The key to look for.</param>
        /// <returns>True when the key is present.</returns>
        public bool HasKey(string key)
        {
            return Entries.ContainsKey(key);
        }

        /// <summary>
        /// Parses a plist, tolerating a binary plist, a malformed plist or a plist whose root is not a dictionary.
        /// </summary>
        /// <param name="path">The repository relative path of the plist.</param>
        /// <param name="text">The text of the plist.</param>
        /// <returns>The parsed document, empty when nothing could be read.</returns>
        public static PlistDocument Load(string path, string text)
        {
            Dictionary<string, XElement> entries = new Dictionary<string, XElement>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text) || text.StartsWith("bplist", StringComparison.Ordinal))
            {
                return new PlistDocument(path, entries);
            }

            try
            {
                XmlReaderSettings settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    XmlResolver = null
                };

                using StringReader reader = new StringReader(text);
                using XmlReader xml = XmlReader.Create(reader, settings);
                XDocument document = XDocument.Load(xml);
                XElement? dictionary = document.Root == null
                    ? null
                    : string.Equals(document.Root.Name.LocalName, "dict", StringComparison.Ordinal)
                        ? document.Root
                        : document.Descendants().FirstOrDefault(element => string.Equals(element.Name.LocalName, "dict", StringComparison.Ordinal));

                if (dictionary != null)
                {
                    entries = ReadEntries(dictionary);
                }
            }
            catch (XmlException ex)
            {
                // A malformed plist is an ordinary finding for the collector; the rest of the scan continues.
                LogMessage.Warning("PlistDocument.Load: the plist at '" + path + "' is not well formed XML.", ex);
            }
            catch (InvalidOperationException ex)
            {
                // The same: a plist that cannot be read must not end the audit.
                LogMessage.Warning("PlistDocument.Load: the plist at '" + path + "' could not be read as a property list.", ex);
            }

            return new PlistDocument(path, entries);
        }

        /// <summary>
        /// Reads the key/value pairs of a dictionary element.
        /// </summary>
        /// <param name="dictionary">The dictionary element.</param>
        /// <returns>The entries, keyed by the plist key.</returns>
        private static Dictionary<string, XElement> ReadEntries(XElement dictionary)
        {
            Dictionary<string, XElement> entries = new Dictionary<string, XElement>(StringComparer.Ordinal);
            string? key = null;
            foreach (XElement child in dictionary.Elements())
            {
                if (string.Equals(child.Name.LocalName, "key", StringComparison.Ordinal))
                {
                    key = child.Value;
                }
                else if (key != null)
                {
                    entries[key] = child;
                    key = null;
                }
            }

            return entries;
        }
    }

    /// <summary>
    /// One service declared in an Android manifest.
    /// </summary>
    internal sealed class AndroidService
    {
        /// <summary>
        /// Creates a service entry.
        /// </summary>
        /// <param name="name">The service name.</param>
        /// <param name="foregroundServiceType">The declared foreground service type, or an empty string.</param>
        public AndroidService(string name, string foregroundServiceType)
        {
            Name = name;
            ForegroundServiceType = foregroundServiceType;
        }

        /// <summary>
        /// The declared foreground service type, or an empty string when the service declares none.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ForegroundServiceType { get; }

        /// <summary>
        /// The service name.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
    }

    /// <summary>
    /// A parsed Android manifest: permissions, services, target API level and metadata.
    /// </summary>
    internal sealed class AndroidManifestDocument
    {
        /// <summary>
        /// Creates a manifest document.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="permissions">The declared permissions without the <c>android.permission.</c> prefix.</param>
        /// <param name="services">The declared services.</param>
        /// <param name="targetSdkVersion">The declared target SDK version, or null.</param>
        /// <param name="metaData">The declared metadata entries.</param>
        private AndroidManifestDocument(
            string path,
            IReadOnlyList<string> permissions,
            IReadOnlyList<AndroidService> services,
            int? targetSdkVersion,
            IReadOnlyList<KeyValuePair<string, string>> metaData)
        {
            Path = path;
            Permissions = permissions;
            Services = services;
            TargetSdkVersion = targetSdkVersion;
            MetaData = metaData;
        }

        /// <summary>
        /// The declared metadata entries, keyed by name.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<KeyValuePair<string, string>> MetaData { get; }

        /// <summary>
        /// The repository relative path of the manifest.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }

        /// <summary>
        /// The declared permissions, without the <c>android.permission.</c> prefix.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Permissions { get; }

        /// <summary>
        /// The declared services.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<AndroidService> Services { get; }

        /// <summary>
        /// The declared target SDK version, or null when the manifest does not declare one.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int? TargetSdkVersion { get; }

        /// <summary>
        /// Parses a manifest, tolerating a malformed file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="text">The manifest text.</param>
        /// <returns>The parsed manifest, empty when nothing could be read.</returns>
        public static AndroidManifestDocument Load(string path, string text)
        {
            List<string> permissions = new List<string>();
            List<AndroidService> services = new List<AndroidService>();
            List<KeyValuePair<string, string>> metaData = new List<KeyValuePair<string, string>>();
            int? targetSdkVersion = null;

            if (string.IsNullOrEmpty(text))
            {
                return new AndroidManifestDocument(path, permissions, services, targetSdkVersion, metaData);
            }

            try
            {
                XmlReaderSettings settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    XmlResolver = null
                };

                using StringReader reader = new StringReader(text);
                using XmlReader xml = XmlReader.Create(reader, settings);
                XDocument document = XDocument.Load(xml);

                foreach (XElement element in document.Descendants())
                {
                    string name = element.Name.LocalName;
                    if (string.Equals(name, "uses-permission", StringComparison.Ordinal)
                        || string.Equals(name, "uses-permission-sdk-23", StringComparison.Ordinal))
                    {
                        string permission = Attribute(element, "name");
                        if (permission.Length > 0)
                        {
                            permissions.Add(StripPermissionPrefix(permission));
                        }
                    }
                    else if (string.Equals(name, "service", StringComparison.Ordinal))
                    {
                        services.Add(new AndroidService(Attribute(element, "name"), Attribute(element, "foregroundServiceType")));
                    }
                    else if (string.Equals(name, "meta-data", StringComparison.Ordinal))
                    {
                        metaData.Add(new KeyValuePair<string, string>(Attribute(element, "name"), Attribute(element, "value")));
                    }
                    else if (string.Equals(name, "uses-sdk", StringComparison.Ordinal))
                    {
                        string target = Attribute(element, "targetSdkVersion");
                        int parsed;
                        if (int.TryParse(target, out parsed))
                        {
                            targetSdkVersion = parsed;
                        }
                    }
                }
            }
            catch (XmlException ex)
            {
                // A malformed manifest is reported by the profile controls as a missing declaration, not a crash.
                LogMessage.Warning("AndroidManifestDocument.Load: the manifest at '" + path + "' is not well formed XML.", ex);
            }

            return new AndroidManifestDocument(path, permissions, services, targetSdkVersion, metaData);
        }

        /// <summary>
        /// Reads an attribute by local name, so the <c>android:</c> namespace prefix does not matter.
        /// </summary>
        /// <param name="element">The element to read.</param>
        /// <param name="localName">The local name of the attribute.</param>
        /// <returns>The value, or an empty string when absent.</returns>
        private static string Attribute(XElement element, string localName)
        {
            XAttribute? attribute = element.Attributes().FirstOrDefault(candidate => string.Equals(candidate.Name.LocalName, localName, StringComparison.Ordinal));
            return attribute == null ? string.Empty : attribute.Value;
        }

        /// <summary>
        /// Removes the <c>android.permission.</c> prefix from a manifest permission name.
        /// </summary>
        /// <param name="permission">The permission name as written.</param>
        /// <returns>The short permission name.</returns>
        private static string StripPermissionPrefix(string permission)
        {
            const string Prefix = "android.permission.";
            return permission.StartsWith(Prefix, StringComparison.Ordinal) ? permission.Substring(Prefix.Length) : permission;
        }
    }

    /// <summary>
    /// The one scan both store profiles share: the text files, the parsed Apple property lists and the parsed Android
    /// manifests. Reading the checkout once keeps the Apple and Google runs looking at exactly the same code.
    /// </summary>
    internal sealed class MobileProjectScan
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
            foreach (string token in tokens)
            {
                if (CodeContains(token))
                {
                    return true;
                }
            }

            return false;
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
                foreach (string candidate in CodeExtensions)
                {
                    if (string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase))
                    {
                        yield return file;
                        break;
                    }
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
                foreach (string candidate in DependencyNames)
                {
                    if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                    {
                        yield return file;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Builds a finding at the first file that carries a token, or at the whole checkout when no file does.
        /// </summary>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="remediation">How to fix it.</param>
        /// <param name="token">The token whose file and line the finding should name, or null.</param>
        /// <returns>The finding.</returns>
        public Finding FindingAt(string ruleId, FindingSeverity severity, string message, string remediation, string? token)
        {
            Finding finding = new Finding
            {
                RuleId = ruleId,
                severity = severity,
                Message = message,
                Remediation = remediation,
                FilePath = string.Empty,
                line = 0
            };

            if (token != null)
            {
                ScannedFile? file = FirstFileContaining(token);
                if (file != null)
                {
                    finding.FilePath = file.Path;
                    finding.line = file.LineOf(token);
                }
            }

            return finding;
        }

        /// <summary>
        /// Finds the first source code file containing a token.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no code file contains the token.</returns>
        public ScannedFile? FirstCodeFileContaining(string token)
        {
            foreach (ScannedFile file in CodeFiles())
            {
                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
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
        public ScannedFile? FirstFileContaining(string token)
        {
            foreach (ScannedFile file in Files)
            {
                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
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
            foreach (AndroidManifestDocument manifest in AndroidManifests)
            {
                if (manifest.TargetSdkVersion.HasValue && (!target.HasValue || manifest.TargetSdkVersion.Value > target.Value))
                {
                    target = manifest.TargetSdkVersion;
                }
            }

            Regex equals = new Regex(@"targetSdk(?:Version)?\s*=\s*[""']?(\d+)", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));
            Regex spaced = new Regex(@"targetSdk(?:Version)?\s+(\d+)", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));
            foreach (ScannedFile file in DependencyFiles())
            {
                foreach (Match match in equals.Matches(file.Text))
                {
                    target = Higher(target, match);
                }

                foreach (Match match in spaced.Matches(file.Text))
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

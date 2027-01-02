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
}

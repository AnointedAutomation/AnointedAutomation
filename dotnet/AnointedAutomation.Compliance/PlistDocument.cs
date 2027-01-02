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

            foreach (XElement child in element.Elements().Where(child => string.Equals(child.Name.LocalName, "dict", StringComparison.Ordinal)))
            {
                values.Add(new PlistDocument(Path, ReadEntries(child)));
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

            foreach (XElement child in element.Elements().Where(child => string.Equals(child.Name.LocalName, "string", StringComparison.Ordinal)))
            {
                values.Add(child.Value);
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
                XElement? dictionary = document.Descendants().FirstOrDefault(
                    element => string.Equals(element.Name.LocalName, "dict", StringComparison.Ordinal));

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
}

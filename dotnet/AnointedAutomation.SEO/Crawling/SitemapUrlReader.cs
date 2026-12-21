// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>
    /// Reads the URLs a sitemap document names, so a caller that places no requests still gets its page list: the
    /// <c>&lt;loc&gt;</c> values of a <c>&lt;urlset&gt;</c> in document order, or the child sitemap URLs of a
    /// <c>&lt;sitemapindex&gt;</c>. A malformed document is refused instead of being read as empty.
    /// </summary>
    public static class SitemapUrlReader
    {
        /// <summary>Reads the URLs of one sitemap document.</summary>
        /// <param name="sitemapXml">The sitemap body.</param>
        /// <returns>
        /// The <c>&lt;loc&gt;</c> values in document order, trimmed, with a duplicate removed after its first
        /// appearance.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="sitemapXml"/> is null.</exception>
        /// <exception cref="FormatException">
        /// The document is not well-formed XML (the message names the line and position), or its root element is
        /// neither <c>&lt;urlset&gt;</c> nor <c>&lt;sitemapindex&gt;</c>.
        /// </exception>
        public static IReadOnlyList<string> ReadUrls(string sitemapXml)
        {
            if (sitemapXml == null)
            {
                throw new ArgumentNullException(nameof(sitemapXml));
            }
            XDocument document = Parse(sitemapXml);
            XElement? root = document.Root;
            if (root == null)
            {
                throw new FormatException("The sitemap has no root element.");
            }
            string entryName = GetEntryName(root);
            List<string> urls = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (XElement entry in root.Elements())
            {
                if (!string.Equals(entry.Name.LocalName, entryName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                foreach (XElement child in entry.Elements())
                {
                    if (!string.Equals(child.Name.LocalName, "loc", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string value = child.Value.Trim();
                    if (value.Length > 0 && seen.Add(value))
                    {
                        urls.Add(value);
                    }
                    break;
                }
            }
            return urls;
        }

        private static string GetEntryName(XElement root)
        {
            string rootName = root.Name.LocalName;
            bool isIndex = string.Equals(rootName, "sitemapindex", StringComparison.OrdinalIgnoreCase);
            if (!isIndex && !string.Equals(rootName, "urlset", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("The sitemap root element is <" + rootName + ">, not <urlset> or <sitemapindex>.");
            }
            return isIndex ? "sitemap" : "url";
        }

        /// <summary>Parses the document, naming the line and position when it is not well formed.</summary>
        /// <param name="sitemapXml">The sitemap body.</param>
        /// <returns>The parsed document.</returns>
        /// <exception cref="FormatException">The document is not well-formed XML.</exception>
        private static XDocument Parse(string sitemapXml)
        {
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            };
            try
            {
                using (StringReader text = new StringReader(sitemapXml))
                {
                    using (XmlReader reader = XmlReader.Create(text, settings))
                    {
                        return XDocument.Load(reader);
                    }
                }
            }
            catch (XmlException exception)
            {
                LogMessage.Warning("A sitemap could not be read: it is not well-formed XML.", exception);
                throw new FormatException(
                    "The sitemap is not well-formed XML at line " + exception.LineNumber + ", position " + exception.LinePosition + ": " + exception.Message,
                    exception);
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml;

namespace AnointedAutomation.ETL
{
    /// <summary>Streams XML records with DTD/external entities disabled.</summary>
    public static class XmlRecordReader
    {
        /// <summary>Reads XML records.</summary>
        public static IEnumerable<Dictionary<string, string>> Read(Stream stream, string recordElement, CancellationToken cancellationToken = default)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }
            if (string.IsNullOrWhiteSpace(recordElement))
            {
                throw new ArgumentException("record element required", nameof(recordElement));
            }
            return ReadIterator(stream, recordElement, cancellationToken);
        }

        private static IEnumerable<Dictionary<string, string>> ReadIterator(Stream stream, string recordElement, CancellationToken cancellationToken)
        {
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreWhitespace = true,
                CheckCharacters = true
            };
            using XmlReader reader = XmlReader.Create(stream, settings);
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.Name, recordElement, StringComparison.Ordinal))
                {
                    Dictionary<string, string> record = new Dictionary<string, string>(StringComparer.Ordinal);
                    if (reader.HasAttributes)
                    {
                        while (reader.MoveToNextAttribute())
                        {
                            record[reader.Name] = reader.Value;
                        }
                        reader.MoveToElement();
                    }
                    string inner = reader.ReadInnerXml();
                    record["_value"] = inner;
                    yield return record;
                }
            }
        }
    }
}

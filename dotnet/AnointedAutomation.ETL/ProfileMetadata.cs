// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    internal static class ProfileMetadata
    {
        internal static IReadOnlyDictionary<string, string> Copy(IReadOnlyDictionary<string, string> metadata, string owner)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in metadata)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) { throw new ArgumentException(owner + " has provider metadata with an empty key.", nameof(metadata)); }
                if (pair.Value == null) { throw new ArgumentException(owner + " has no value for provider metadata '" + pair.Key + "'.", nameof(metadata)); }
                copy.Add(pair.Key, pair.Value);
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    internal static class ProfileNames
    {
        internal static IReadOnlyList<string> Copy(IReadOnlyList<string> names, string owner)
        {
            if (names == null) { throw new ArgumentNullException(nameof(names)); }
            List<string> copy = new List<string>(names.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < names.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i])) { throw new ArgumentException(owner + " has an empty name.", nameof(names)); }
                if (!seen.Add(names[i])) { throw new ArgumentException(owner + " names '" + names[i] + "' more than once.", nameof(names)); }
                copy.Add(names[i]);
            }

            return new ReadOnlyCollection<string>(copy);
        }
    }
}

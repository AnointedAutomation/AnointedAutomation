// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    internal static class ProfileLists
    {
        internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string owner)
            where T : class
        {
            if (items == null) { throw new ArgumentNullException(nameof(items)); }
            List<T> copy = new List<T>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) { throw new ArgumentException(owner + " contains a null entry.", nameof(items)); }
                copy.Add(items[i]);
            }

            return new ReadOnlyCollection<T>(copy);
        }
    }
}

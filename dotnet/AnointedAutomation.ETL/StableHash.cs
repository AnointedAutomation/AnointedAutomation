// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>A deterministic FNV-1a hash used to partition rows; unlike string.GetHashCode it is stable across processes.</summary>
    internal static class StableHash
    {
        public static int Bucket(string value, int buckets)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (buckets < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(buckets), "The bucket count must be at least 1.");
            }

            ulong hash = 14695981039346656037UL;
            for (int index = 0; index < value.Length; index++)
            {
                hash ^= value[index];
                hash *= 1099511628211UL;
            }

            return (int)(hash % (ulong)buckets);
        }
    }
}

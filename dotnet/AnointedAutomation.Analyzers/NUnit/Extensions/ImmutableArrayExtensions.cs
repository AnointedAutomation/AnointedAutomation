// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Extensions/ImmutableArrayExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class ImmutableArrayExtensions
    {
        public static bool TryGetValue<TKey, TValue>(this ImmutableArray<KeyValuePair<TKey, TValue>> @this,
            TKey key, out TValue value)
        {
            KeyValuePair<TKey, TValue>? match = @this.Where(keyValue => Equals(keyValue.Key, key)).Cast<KeyValuePair<TKey, TValue>?>().FirstOrDefault();
            if (match != null)
            {
                value = match.Value.Value;
                return true;
            }

            value = default!;
            return false;
        }
    }
}

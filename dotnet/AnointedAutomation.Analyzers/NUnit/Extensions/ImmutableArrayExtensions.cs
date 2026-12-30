// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/ImmutableArrayExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class ImmutableArrayExtensions
    {
        public static bool TryGetValue<TKey, TValue>(this ImmutableArray<KeyValuePair<TKey, TValue>> @this,
            TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            KeyValuePair<TKey, TValue>? found = @this.FirstOrDefault(kvp => Equals(kvp.Key, key));
            if (found.HasValue)
            {
                value = found.Value.Value;
                return true;
            }

            value = default;
            return false;
        }
    }
}

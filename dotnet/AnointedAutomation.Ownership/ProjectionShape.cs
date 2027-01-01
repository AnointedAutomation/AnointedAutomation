// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Runtime.CompilerServices;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// The cached projection shape check for one <typeparamref name="TView"/>. A projection must be an unmanaged
    /// value type, a string, or a type marked with <see cref="ImmutableViewAttribute"/>.
    /// </summary>
    /// <typeparam name="TView">The projected read view type.</typeparam>
    internal static class ProjectionShape<TView>
    {
        /// <summary>
        /// True when <typeparamref name="TView"/> is an allowed read projection shape.
        /// </summary>
#pragma warning disable S2743 // The cache is intentionally one bool per closed generic view type.
        internal static readonly bool IsAllowed = ComputeIsAllowed();
#pragma warning restore S2743

        private static bool ComputeIsAllowed()
        {
            if (typeof(TView) == typeof(string))
            {
                return true;
            }

            if (!RuntimeHelpers.IsReferenceOrContainsReferences<TView>())
            {
                return true;
            }

            return Attribute.IsDefined(typeof(TView), typeof(ImmutableViewAttribute), false);
        }
    }
}

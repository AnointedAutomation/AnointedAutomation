// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The names a template field transform can use. A loader rejects any other name, so a typo fails before a report
    /// is written. #918 adds the implementations to this class and no new name.
    /// </summary>
    public static class TransformRegistry
    {
        private static readonly string[] Names =
        {
            "sum",
            "count",
            "average",
            "percent",
            "join",
            "date-format",
            "round",
            "currency",
        };

        /// <summary>Tells whether a transform name is one the kit knows.</summary>
        /// <param name="name">The transform name, for example <c>sum</c>. Not null.</param>
        /// <returns>True when the name is known. The check is ordinal and case sensitive.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public static bool IsKnown(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            for (int i = 0; i < Names.Length; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}

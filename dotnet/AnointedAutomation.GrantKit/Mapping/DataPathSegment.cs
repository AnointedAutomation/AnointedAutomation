// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One step of a <see cref="DataPath"/>: a property name and the selector that follows it. Immutable, and made
    /// only by <see cref="DataPath.Parse"/>, so a segment always names a property that follows the path grammar.
    /// </summary>
    public sealed class DataPathSegment
    {
        internal DataPathSegment(
            string name,
            SelectorKind selector,
            int index,
            string? filterName,
            string? filterValue)
        {
            Name = name;
            this.selector = selector;
            this.index = index;
            FilterName = filterName;
            FilterValue = filterValue;
        }

        /// <summary>The property name of this step.</summary>
        public string Name { get; }

        /// <summary>What this step takes from the value its name reached.</summary>
        public SelectorKind selector { get; }

        /// <summary>The array position of an <see cref="SelectorKind.Index"/> step, and 0 for every other kind.</summary>
        public int index { get; }

        /// <summary>The property compared by a <see cref="SelectorKind.Filter"/> step, or null for every other kind.</summary>
        public string? FilterName { get; }

        /// <summary>The value compared by a <see cref="SelectorKind.Filter"/> step, or null for every other kind.</summary>
        public string? FilterValue { get; }

        /// <summary>Writes the step as the path grammar writes it, for example <c>programs[name=Youth]</c>.</summary>
        /// <returns>The canonical text of the step.</returns>
        public override string ToString()
        {
            if (selector == SelectorKind.Index)
            {
                return Name + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            }
            if (selector == SelectorKind.All)
            {
                return Name + "[*]";
            }
            if (selector == SelectorKind.Filter)
            {
                return Name + "[" + FilterName + "=" + FilterValue + "]";
            }
            if (selector != SelectorKind.NoSelector)
            {
                throw new InvalidOperationException("A segment selector is one of the selector kinds.");
            }
            return Name;
        }
    }
}

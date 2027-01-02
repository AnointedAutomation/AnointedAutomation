// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// One sort key: a registered field and its direction.
    /// </summary>
    public sealed class SortKey
    {
        /// <summary>
        /// Creates a sort key for <paramref name="field"/> in <paramref name="direction"/>.
        /// </summary>
        /// <param name="field">The registered field name; ordinal, case-sensitive, must not be null or white space.</param>
        /// <param name="direction">The sort direction; must not be <see cref="SortDirection.None"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="field"/> is white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="direction"/> is <see cref="SortDirection.None"/>.</exception>
        public SortKey(string field, SortDirection direction)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field), "The sort field must not be null.");
            }

            if (field.Length == 0 || field.Trim().Length == 0)
            {
                throw new ArgumentException("The sort field must not be white space.", nameof(field));
            }

            if (direction == SortDirection.None)
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "The sort direction must not be None.");
            }

            Field = field;
            Direction = direction;
        }

        /// <summary>Gets the sort direction.</summary>
        public SortDirection Direction { get; }

        /// <summary>Gets the registered field name.</summary>
        public string Field { get; }
    }
}

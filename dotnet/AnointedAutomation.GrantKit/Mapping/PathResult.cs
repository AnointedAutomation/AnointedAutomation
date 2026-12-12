// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What one path found in the program data: whether it found anything, every matching value in document order,
    /// and the canonical path prefix where resolution stopped when it found nothing. A missing value is this result,
    /// never an exception, so a mapper can report it as a finding.
    /// </summary>
    public sealed class PathResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="found">True when the path found at least one value.</param>
        /// <param name="Values">Every matching value in document order. Not null.</param>
        /// <param name="FailedAt">The canonical path prefix where resolution stopped, or null when it found a value.</param>
        /// <exception cref="ArgumentNullException"><paramref name="Values"/> is null.</exception>
        /// <exception cref="ArgumentException">A result that found nothing does not name where it stopped, or one that found a value does.</exception>
        public PathResult(bool found, IReadOnlyList<JsonElement> Values, string? FailedAt)
        {
            if (Values == null)
            {
                throw new ArgumentNullException(nameof(Values));
            }
            if (!found && string.IsNullOrWhiteSpace(FailedAt))
            {
                throw new ArgumentException("A result that found nothing names where it stopped.", nameof(FailedAt));
            }
            if (found && FailedAt != null)
            {
                throw new ArgumentException("A result that found a value stopped nowhere.", nameof(FailedAt));
            }

            this.found = found;
            this.Values = new List<JsonElement>(Values).AsReadOnly();
            this.FailedAt = FailedAt;
        }

        /// <summary>True when the path found at least one value.</summary>
        public bool found { get; }

        /// <summary>Every matching value, flattened in document order.</summary>
        public IReadOnlyList<JsonElement> Values { get; }

        /// <summary>The canonical path prefix where resolution stopped, or null when the path found a value.</summary>
        public string? FailedAt { get; }
    }
}

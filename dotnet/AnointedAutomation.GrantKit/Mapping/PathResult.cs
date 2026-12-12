// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What a <see cref="DataPath"/> found when it was resolved: every matching value, flattened in document order, or
    /// the canonical path prefix where resolution stopped. Immutable.
    /// </summary>
    public sealed class PathResult
    {
        private readonly List<JsonElement> _values;

        private PathResult(bool found, List<JsonElement> values, string? failedAt)
        {
            this.found = found;
            _values = values;
            FailedAt = failedAt;
        }

        /// <summary>True when the path reached at least one value.</summary>
        public bool found { get; }

        /// <summary>The matching values in document order; empty when <see cref="found"/> is false.</summary>
        public IReadOnlyList<JsonElement> Values { get { return _values.AsReadOnly(); } }

        /// <summary>The canonical path prefix where resolution stopped, or null when the path was found.</summary>
        public string? FailedAt { get; }

        internal static PathResult FromValues(List<JsonElement> values)
        {
            return new PathResult(true, values, null);
        }

        internal static PathResult FromFailure(string? failedAt)
        {
            return new PathResult(false, new List<JsonElement>(), failedAt);
        }
    }
}

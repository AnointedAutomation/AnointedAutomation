// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Represents the result of a mapping operation.
    /// </summary>
    public sealed class MapResult
    {
        private readonly ImmutableArray<MapError> _errors;
        private readonly JsonObject? _target;

        /// <summary>
        /// Initializes a new instance of the <see cref="MapResult"/> class.
        /// </summary>
        /// <param name="target">The mapped target object, or null if any errors occurred.</param>
        /// <param name="errors">The list of errors that occurred during mapping.</param>
        /// <exception cref="ArgumentNullException"><paramref name="errors"/> is null.</exception>
        public MapResult(JsonObject? target, IReadOnlyList<MapError> errors)
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }

            _target = target;
            _errors = errors.ToImmutableArray();
        }

        /// <summary>
        /// Gets the list of errors that occurred during mapping.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<MapError> Errors
        {
            get { return _errors; }
        }

        /// <summary>
        /// Gets a value indicating whether the mapping succeeded (no errors).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Success
        {
            get { return _errors.Length == 0; }
        }

        /// <summary>
        /// Gets the mapped target object, or null if any errors occurred.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public JsonObject? Target
        {
            get { return _target; }
        }
    }
}
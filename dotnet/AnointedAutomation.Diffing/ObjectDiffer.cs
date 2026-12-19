// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// Compares two plain .NET objects by serializing them to JSON with cycle-safe handling and diffing the result.
    /// </summary>
    public static class ObjectDiffer
    {
        /// <summary>
        /// Computes the changes from <paramref name="before"/> to <paramref name="after"/>.
        /// </summary>
        /// <param name="before">The starting object, or null.</param>
        /// <param name="after">The target object, or null.</param>
        /// <param name="options">The JSON diff options, including array key mappings.</param>
        /// <param name="maxDepth">The maximum serialization depth. Must be one or greater.</param>
        /// <returns>The JSON changes between the serialized objects.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxDepth"/> is zero or negative.</exception>
        public static IReadOnlyList<JsonChange> Diff(object? before, object? after, JsonDiffOptions options, int maxDepth)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (maxDepth < 1)
            {
                throw new ArgumentException("The maximum depth must be one or greater, but it is " + maxDepth + ".", nameof(maxDepth));
            }

            JsonSerializerOptions serializerOptions = new JsonSerializerOptions
            {
                ReferenceHandler = ReferenceHandler.IgnoreCycles,
                MaxDepth = maxDepth,
            };

            JsonNode? beforeNode = JsonSerializer.SerializeToNode(before, serializerOptions);
            JsonNode? afterNode = JsonSerializer.SerializeToNode(after, serializerOptions);

            return JsonDiffer.Diff(beforeNode, afterNode, options);
        }
    }
}

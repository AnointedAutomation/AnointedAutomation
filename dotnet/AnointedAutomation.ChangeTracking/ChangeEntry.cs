// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// One tracked change: the JSON Pointer path, the kind and the detached old and new values.
    /// </summary>
    public sealed class ChangeEntry
    {
        /// <summary>
        /// Creates one tracked change.
        /// </summary>
        /// <param name="path">The RFC 6901 JSON Pointer path to the changed value.</param>
        /// <param name="kind">Whether the value was added, removed or updated.</param>
        /// <param name="oldValue">The detached value before the change, or null when the value did not exist.</param>
        /// <param name="newValue">The detached value after the change, or null when the value does not exist.</param>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="kind"/> is <see cref="ChangeKind.Unknown"/>.</exception>
        public ChangeEntry(string path, ChangeKind kind, JsonNode? oldValue, JsonNode? newValue)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (kind == ChangeKind.Unknown)
            {
                throw new ArgumentException("The change kind must be Added, Removed or Updated, but it is Unknown.", nameof(kind));
            }

            Path = path;
            Kind = kind;
            OldValue = oldValue;
            NewValue = newValue;
        }

        /// <summary>Gets whether the value was added, removed or updated.</summary>
        public ChangeKind Kind { get; }

        /// <summary>Gets the detached value after the change, or null when the value does not exist.</summary>
        public JsonNode? NewValue { get; }

        /// <summary>Gets the detached value before the change, or null when the value did not exist.</summary>
        public JsonNode? OldValue { get; }

        /// <summary>Gets the RFC 6901 JSON Pointer path to the changed value.</summary>
        public string Path { get; }
    }
}

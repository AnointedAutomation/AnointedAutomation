// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// One change in a JSON diff, identified by a JSON Pointer path.
    /// </summary>
    public sealed class JsonChange
    {
        /// <summary>
        /// Creates one JSON change.
        /// </summary>
        /// <param name="path">The JSON Pointer path to the changed value.</param>
        /// <param name="kind">Whether the value was added, removed or changed.</param>
        /// <param name="beforeExists">True when a before value exists at the path.</param>
        /// <param name="before">The before value, or null when it does not exist.</param>
        /// <param name="afterExists">True when an after value exists at the path.</param>
        /// <param name="after">The after value, or null when it does not exist.</param>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        public JsonChange(string path, ChangeKind kind, bool beforeExists, JsonNode? before, bool afterExists, JsonNode? after)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Kind = kind;
            BeforeExists = beforeExists;
            Before = before;
            AfterExists = afterExists;
            After = after;
        }

        /// <summary>The after value, or null when it does not exist.</summary>
        public JsonNode? After { get; }

        /// <summary>True when an after value exists at the path.</summary>
        public bool AfterExists { get; }

        /// <summary>The before value, or null when it does not exist.</summary>
        public JsonNode? Before { get; }

        /// <summary>True when a before value exists at the path.</summary>
        public bool BeforeExists { get; }

        /// <summary>Whether the value was added, removed or changed.</summary>
        public ChangeKind Kind { get; }

        /// <summary>The JSON Pointer path to the changed value.</summary>
        public string Path { get; }
    }
}

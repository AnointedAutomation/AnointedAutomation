// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Capabilities an incremental source must advertise.</summary>
    public sealed class IncrementalSourceCapabilities
    {
        /// <summary>Creates capabilities.</summary>
        /// <param name="cursorKind">Cursor policy.</param>
        /// <param name="immutableKey">True when the source key never changes.</param>
        /// <param name="consistentUpperBound">True when the source can provide a consistent upper bound.</param>
        /// <param name="supportsChangeDataCapture">True when the source exposes native change data capture.</param>
        /// <param name="supportsTombstones">True when the source can emit explicit tombstones.</param>
        public IncrementalSourceCapabilities(IncrementalCursorKind cursorKind, bool immutableKey, bool consistentUpperBound, bool supportsChangeDataCapture, bool supportsTombstones)
        {
            if (cursorKind == IncrementalCursorKind.Unknown)
            {
                throw new ArgumentException("The incremental cursor kind must be specified.", nameof(cursorKind));
            }

            CursorKind = cursorKind;
            ImmutableKey = immutableKey;
            ConsistentUpperBound = consistentUpperBound;
            SupportsChangeDataCapture = supportsChangeDataCapture;
            SupportsTombstones = supportsTombstones;
        }

        /// <summary>Gets the cursor policy.</summary>
        public IncrementalCursorKind CursorKind { get; }

        /// <summary>Gets whether the source key is immutable.</summary>
        public bool ImmutableKey { get; }

        /// <summary>Gets whether a consistent upper bound is available.</summary>
        public bool ConsistentUpperBound { get; }

        /// <summary>Gets whether the source exposes native change data capture.</summary>
        public bool SupportsChangeDataCapture { get; }

        /// <summary>Gets whether the source can emit explicit tombstones.</summary>
        public bool SupportsTombstones { get; }
    }

}

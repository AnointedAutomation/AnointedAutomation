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
    /// <summary>A source record with its cursor and an optional explicit tombstone flag.</summary>
    public sealed class IncrementalRecord
    {
        /// <summary>Creates a record.</summary>
        /// <param name="record">Stable source record.</param>
        /// <param name="cursor">Cursor of the record.</param>
        /// <param name="isTombstone">True when the source explicitly marks the record as deleted.</param>
        public IncrementalRecord(SourceRecord record, IncrementalCursor cursor, bool isTombstone = false)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            if (cursor == null)
            {
                throw new ArgumentNullException(nameof(cursor));
            }

            Record = record;
            Cursor = cursor;
            IsTombstone = isTombstone;
        }

        /// <summary>Gets the underlying stable record.</summary>
        public SourceRecord Record { get; }

        /// <summary>Gets the stable source id.</summary>
        public string SourceId => Record.SourceId;

        /// <summary>Gets the source payload.</summary>
        public JsonObject Data => Record.Data;

        /// <summary>Gets the cursor.</summary>
        public IncrementalCursor Cursor { get; }

        /// <summary>Gets whether the source explicitly marks this row as deleted.</summary>
        public bool IsTombstone { get; }

        /// <summary>Gets the canonical version text.</summary>
        public string Version => Cursor.Canonical;
    }

}

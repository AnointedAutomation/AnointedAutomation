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
    /// <summary>Shared applied-version state for incremental and backfill checkpoints.</summary>
    public abstract class IncrementalCheckpointBase
    {
        /// <summary>Creates the base checkpoint and copies the applied versions.</summary>
        /// <param name="appliedVersions">Applied source id to canonical version text.</param>
        protected IncrementalCheckpointBase(IReadOnlyDictionary<string, string> appliedVersions)
        {
            if (appliedVersions == null)
            {
                throw new ArgumentNullException(nameof(appliedVersions));
            }

            Dictionary<string, string> copy = CopyAppliedVersions(appliedVersions);
            AppliedVersions = new ReadOnlyDictionary<string, string>(copy);
        }

        /// <summary>Gets applied source ids to canonical version text.</summary>
        public IReadOnlyDictionary<string, string> AppliedVersions { get; }

        /// <summary>Gets the applied cursor for a source id, or null when it was not applied.</summary>
        /// <param name="sourceId">Stable source id.</param>
        /// <returns>The applied cursor, or null.</returns>
        public IncrementalCursor? GetAppliedCursor(string sourceId)
        {
            if (sourceId == null)
            {
                throw new ArgumentNullException(nameof(sourceId));
            }

            string? canonical;
            if (!AppliedVersions.TryGetValue(sourceId, out canonical))
            {
                return null;
            }

            return IncrementalCursor.Parse(canonical);
        }

        /// <summary>Copies and validates applied versions.</summary>
        private static Dictionary<string, string> CopyAppliedVersions(IReadOnlyDictionary<string, string> appliedVersions)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(appliedVersions.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in appliedVersions)
            {
                if (entry.Key == null)
                {
                    throw new ArgumentException("The applied versions contain a null source id.", nameof(appliedVersions));
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The applied version for '" + entry.Key + "' must not be empty.", nameof(appliedVersions));
                }

                IncrementalCursor.Parse(entry.Value);
                copy[entry.Key] = entry.Value;
            }

            return copy;
        }
    }

}

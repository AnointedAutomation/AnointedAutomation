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
    /// <summary>A versioned incremental plan: a migration plan plus bounded overlap and retention policy.</summary>
    public sealed class IncrementalPlan
    {
        /// <summary>Creates a plan.</summary>
        /// <param name="migration">Base migration plan; applies the same mappings and target schema.</param>
        /// <param name="settings">Overlap, sequence overlap and retention policy.</param>
        public IncrementalPlan(MigrationPlan migration, IncrementalSettings settings)
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            Migration = migration;
            Settings = settings;
        }

        /// <summary>Gets the base migration plan.</summary>
        public MigrationPlan Migration { get; }

        /// <summary>Gets the incremental settings.</summary>
        public IncrementalSettings Settings { get; }

        /// <summary>Returns a stable hash for resume and revalidation.</summary>
        public string ComputePlanHash()
        {
            string material = Migration.ComputePlanHash() + "|" + Settings.Canonical;
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
        }
    }

}

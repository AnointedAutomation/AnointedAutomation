// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when the checkout contains a backup mechanism, and otherwise asks a person for the backup policy and the
    /// restore test, because managed backups often live outside the repository and code cannot prove them.
    /// </summary>
    internal sealed class SharedBackupCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show a backup mechanism exists.
        /// </summary>
        private static readonly string[] BackupTokens =
        {
            "backup", "pg_dump", "mysqldump", "mongodump", "snapshot", "restore", "wal-g", "barman", "azure backup",
            "aws backup", "velero"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedBackupCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a backup mechanism and otherwise asks for human evidence.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string token in BackupTokens)
            {
                ScannedFile? file = Scan.FirstFileContaining(token);
                if (file != null)
                {
                    Pass(result, "A backup mechanism was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            NeedsHuman(
                result,
                "No backup configuration was found in the checkout, and managed backups often live outside it, so code cannot prove them.",
                "Attach the backup policy, schedule and scope, naming what data and configuration is covered.",
                "Attach the retention of the backups and where the copies are stored.",
                "Attach the most recent successful restore test and what it proved.");
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when security-relevant events reach an audit log, and fails when the code keeps no audit trail.
    /// </summary>
    internal sealed class SharedAuditLoggingCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show an audit trail exists.
        /// </summary>
        private static readonly string[] AuditTokens = { "audit", "securityevent", "security_event", "audittrail" };

        /// <summary>
        /// The markers that show the audit trail is written.
        /// </summary>
        private static readonly string[] WriteTokens =
        {
            "log", "write", "record", "emit", "info", "warn", "error", "trace", "print", "persist", "insert", "save"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedAuditLoggingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes when an audit marker and a write marker meet in one source file, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                string? auditToken = FirstPresent(file, AuditTokens);
                if (auditToken == null)
                {
                    continue;
                }

                string? writeToken = FirstPresent(file, WriteTokens);
                if (writeToken == null)
                {
                    continue;
                }

                Pass(
                    result,
                    "The code writes security-relevant events to an audit trail ('" + auditToken + "' and '" + writeToken + "').",
                    file.Path,
                    file.LineOf(auditToken));
                return;
            }

            const string Message = "No source file records security-relevant events in an audit log, so access and change events cannot be reviewed.";
            ScannedFile? context = FirstSourceFile();
            if (context == null)
            {
                Fail(result, At(FindingSeverity.High, Message));
                return;
            }

            int line = context.LineOfAny("email", "patient", "record", "account", "user");
            Fail(result, InFile(context.Path, line == 0 ? 1 : line, FindingSeverity.High, Message));
        }

        /// <summary>
        /// Finds the first token a file contains.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The token, or null when none occurs.</returns>
        private static string? FirstPresent(ScannedFile file, string[] tokens)
        {
            return tokens.FirstOrDefault(token => file.Contains(token));
        }
    }
}

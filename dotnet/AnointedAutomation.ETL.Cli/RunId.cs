// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// Shared validation for migration run ids used by both the engine and the job store.
    /// </summary>
    public static class RunId
    {
        /// <summary>Validates a run id.</summary>
        /// <param name="runId">The run id.</param>
        public static void Validate(string runId)
        {
            if (string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException("The run id is required.", nameof(runId));
            }

            if (runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException("The run id is invalid.", nameof(runId));
            }

            if (runId.IndexOf(Path.DirectorySeparatorChar) >= 0 || runId.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
            {
                throw new ArgumentException("The run id is invalid.", nameof(runId));
            }

            if (string.Equals(runId, ".", StringComparison.Ordinal) || string.Equals(runId, "..", StringComparison.Ordinal))
            {
                throw new ArgumentException("The run id is invalid.", nameof(runId));
            }
        }

        /// <summary>Validates a run id.</summary>
        /// <param name="runId">The run id.</param>
        public static void ValidateRunId(string runId)
        {
            Validate(runId);
        }
    }
}

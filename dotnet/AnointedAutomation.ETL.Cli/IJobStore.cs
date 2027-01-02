// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Persists migration jobs in an access-restricted directory.</summary>
    public interface IJobStore
    {
        /// <summary>Clears a cancellation request for the run.</summary>
        /// <param name="runId">The run id.</param>
        void ClearCancel(string runId);

        /// <summary>Returns true when a cancellation was requested for the run.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>True when cancellation was requested.</returns>
        bool IsCancelRequested(string runId);

        /// <summary>Lists all run ids.</summary>
        /// <returns>The run ids.</returns>
        string[] List();

        /// <summary>Loads a job by run id.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job, or null.</returns>
        MigrationJob? Load(string runId);

        /// <summary>Requests cancellation of a running job from any process.</summary>
        /// <param name="runId">The run id.</param>
        void RequestCancel(string runId);

        /// <summary>Saves a job.</summary>
        /// <param name="job">The job.</param>
        void Save(MigrationJob job);
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs the GDPR readiness audit over one checkout. It reads the checkout's code and configuration only: passing is a
    /// readiness signal, not a certification, and the documents code cannot prove stay human evidence.
    /// </summary>
    public static class GdprAuditor
    {
        /// <summary>
        /// The hours a controller has to notify the supervisory authority of a personal data breach (Article 33).
        /// </summary>
        public const int BreachNotificationDeadlineHours = 72;

        /// <summary>
        /// Audits a checkout against the GDPR controls.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <returns>
        /// One validated <see cref="ComplianceRun"/> with the <see cref="ComplianceFramework.Gdpr"/> framework and one
        /// <see cref="ControlResult"/> per control in <see cref="GdprControlCatalog"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="toolVersion"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="toolVersion"/> is empty.</exception>
        /// <exception cref="InvalidOperationException">The run is not consistent.</exception>
        public static ComplianceRun Audit(CollectorContext context, string toolVersion)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (toolVersion == null)
            {
                throw new ArgumentNullException(nameof(toolVersion));
            }

            if (toolVersion.Trim().Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "A GDPR audit needs a tool version.");
            }

            GdprProjectScan scan = GdprProjectScan.Load(context);
            ComplianceRun run = CollectorRunner.Run(
                ComplianceFramework.Gdpr,
                toolVersion,
                context,
                GdprCollectorFactory.Create(scan));
            run.Id = "gdpr";
            run.Validate();
            return run;
        }
    }
}

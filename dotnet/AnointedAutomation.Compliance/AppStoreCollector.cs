// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of every app-store control collector: it owns the scan and the data inventory, stamps the catalog title
    /// on the result and offers the little helpers each control repeats.
    /// </summary>
    internal abstract class AppStoreCollector : IComplianceCollector
    {
        /// <summary>
        /// Creates a collector over one scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        protected AppStoreCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : this(scan, inventory, AppStoreProfile.Unknown)
        {
        }

        /// <summary>
        /// Creates a collector that reports a shared control belonging to one store.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <param name="profile">The store the control belongs to.</param>
        protected AppStoreCollector(MobileProjectScan scan, StoreDataInventory inventory, AppStoreProfile profile)
        {
            Scan = scan;
            Inventory = inventory;
            Profile = profile;
        }

        /// <summary>
        /// The stable id of the control, which is also its rule id.
        /// </summary>
        public abstract string ControlId { get; }

        /// <summary>
        /// The catalog definition of the control.
        /// </summary>
        protected AppStoreControlDefinition Definition
        {
            get
            {
                AppStoreControlDefinition? definition = Profile == AppStoreProfile.Unknown
                    ? AppStoreControlCatalog.Find(ControlId)
                    : AppStoreControlCatalog.Find(ControlId, Profile);
                if (definition == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} is not in the app-store catalog.");
                }

                return definition;
            }
        }

        /// <summary>
        /// The data inventory used by the label and Data safety controls.
        /// </summary>
        protected StoreDataInventory Inventory { get; }

        /// <summary>
        /// The store a shared control belongs to, or Unknown for a collector whose control exists in only one store.
        /// </summary>
        protected AppStoreProfile Profile { get; }

        /// <summary>
        /// The checkout scan.
        /// </summary>
        protected MobileProjectScan Scan { get; }

        /// <summary>
        /// Runs the control over the checkout.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The control result, with its id and catalog title already set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public ControlResult Collect(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ControlResult result = new ControlResult
            {
                ControlId = ControlId,
                Title = Definition.Title
            };

            CollectCore(result);
            return result;
        }

        /// <summary>
        /// Builds a finding at the first file and line that carries a token, or with no location when no file does.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="token">The token to locate, or null.</param>
        /// <returns>The finding.</returns>
        protected Finding At(FindingSeverity severity, string message, string? token)
        {
            return Scan.FindingAt(ControlId, severity, message, Definition.Remediation, token);
        }

        /// <summary>
        /// Fills the result the collector was given.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void CollectCore(ControlResult result);

        /// <summary>
        /// Builds a finding at a known file.
        /// </summary>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding InFile(string filePath, FindingSeverity severity, string message)
        {
            return new Finding
            {
                RuleId = ControlId,
                severity = severity,
                Message = message,
                Remediation = Definition.Remediation,
                FilePath = filePath,
                line = 0
            };
        }

        /// <summary>
        /// Marks a control as not applying to this checkout and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">Why the control does not apply.</param>
        /// <returns>The same result.</returns>
        protected static ControlResult NotApplicable(ControlResult result, string reason)
        {
            result.status = ControlStatus.NotApplicable;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });

            return result;
        }
    }
}

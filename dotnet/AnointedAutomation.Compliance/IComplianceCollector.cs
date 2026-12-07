// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One check over a checkout: it inspects the context and reports a single control result.
    /// </summary>
    public interface IComplianceCollector
    {
        /// <summary>
        /// The stable id of the control this collector checks, for example <c>AA-DOC-LICENSE</c>.
        /// </summary>
        string ControlId { get; }

        /// <summary>
        /// The framework the control belongs to.
        /// </summary>
        ComplianceFramework Framework { get; }

        /// <summary>
        /// Inspects the checkout and reports the control result.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The result of the control; never null.</returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="context"/> is null.</exception>
        ControlResult Collect(CollectorContext context);
    }
}

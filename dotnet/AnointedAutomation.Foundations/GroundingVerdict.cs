// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// The three-valued verdict for one assumption: Grounded, Contradicted or Ungrounded.
    /// Contradiction and undecidability are data, never exceptions.
    /// </summary>
    public enum GroundingVerdict
    {
        /// <summary>
        /// The assumption is linked to theories that exist and its domain is covered.
        /// </summary>
        Grounded,

        /// <summary>
        /// A linked theory exists but its boundary excludes the assumption's domain.
        /// </summary>
        Contradicted,

        /// <summary>
        /// The assumption links to no known theory, or to a theory id that is not in the catalog.
        /// </summary>
        Ungrounded
    }
}

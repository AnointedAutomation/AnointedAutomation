// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// How a theory or an algorithm foundation is supported: proven math, a measured fact, a known
    /// approximation, folklore, or a design tool.
    /// </summary>
    public enum Evidence
    {
        /// <summary>
        /// Proven: the statement follows from a theorem or a specification.
        /// </summary>
        Proven,

        /// <summary>
        /// Empirical: a measured or observed fact.
        /// </summary>
        Empirical,

        /// <summary>
        /// Approximation: a close stand-in for something that is not exactly known.
        /// </summary>
        Approximation,

        /// <summary>
        /// Folklore: a widely repeated but unverified rule.
        /// </summary>
        Folklore,

        /// <summary>
        /// DesignTool: the statement is a design choice, not a law of nature.
        /// </summary>
        DesignTool
    }
}

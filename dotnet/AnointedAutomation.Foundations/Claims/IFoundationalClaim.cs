// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// A foundational claim: a measuring stick from a tradition or a law, carrying its domain, name and how much
    /// survived-falsification weight it has.
    /// </summary>
    /// <typeparam name="TProposition">The proposition vocabulary the foundation uses.</typeparam>
    public interface IFoundationalClaim<in TProposition> where TProposition : class, IProposition
    {
        /// <summary>
        /// Gets whether the foundation is limited to what can be observed from inside the universe, so it does not
        /// bear on beyond-observation propositions.
        /// </summary>
        bool IsIntraUniverse { get; }

        /// <summary>Gets the name of the foundational claim, for example "Genesis 1:1".</summary>
        string Name { get; }

        /// <summary>Gets how much survived-falsification weight the foundation has; zero lends no support.</summary>
        double SurvivedFalsificationWeight { get; }

        /// <summary>Gets whether the foundation asserts the given proposition.</summary>
        bool AssertsProposition(TProposition proposition);

        /// <summary>Gets whether the foundation denies the given proposition.</summary>
        bool DeniesProposition(TProposition proposition);
    }
}

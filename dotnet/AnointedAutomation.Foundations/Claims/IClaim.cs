// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// A claim in the theory layer: a statement made by a tradition, carrying its source and a confidence.
    /// Claims are data; they interact with foundational claims and with one another only through the shared
    /// proposition vocabulary.
    /// </summary>
    /// <typeparam name="TProposition">The proposition vocabulary the claim uses.</typeparam>
    public interface IClaim<TProposition> where TProposition : class, IProposition
    {
        /// <summary>Gets the propositions the claim asserts.</summary>
        System.Collections.Generic.IReadOnlyCollection<TProposition> Asserts { get; }

        /// <summary>Gets how firmly the source holds the claim, 0.0 to 1.0.</summary>
        double Confidence { get; }

        /// <summary>Gets the propositions the claim denies.</summary>
        System.Collections.Generic.IReadOnlyCollection<TProposition> Denies { get; }

        /// <summary>Gets the tradition plus citation, for example "Genesis 1:1" or "materialist cosmology".</summary>
        string Source { get; }

        /// <summary>Gets the claim in plain words.</summary>
        string Statement { get; }

        /// <summary>Gets whether the claim asserts the given proposition.</summary>
        bool AssertsProposition(TProposition proposition);

        /// <summary>Gets whether the claim denies the given proposition.</summary>
        bool DeniesProposition(TProposition proposition);
    }
}

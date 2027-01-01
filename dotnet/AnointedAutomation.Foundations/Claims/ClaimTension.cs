// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// A disagreement between two admitted claims on one proposition. A tension never changes either claim's
    /// verdict; it records that the two cannot both stand.
    /// </summary>
    /// <typeparam name="TClaim">The claim type.</typeparam>
    /// <typeparam name="TProposition">The proposition vocabulary.</typeparam>
    public sealed class ClaimTension<TClaim, TProposition>
        where TClaim : class, IClaim<TProposition>
        where TProposition : class, IProposition
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ClaimTension{TClaim,TProposition}"/> class.
        /// </summary>
        /// <param name="first">The first claim.</param>
        /// <param name="second">The second claim.</param>
        /// <param name="proposition">The proposition they disagree about.</param>
        public ClaimTension(TClaim first, TClaim second, TProposition proposition)
        {
            First = first ?? throw new System.ArgumentNullException(nameof(first));
            Second = second ?? throw new System.ArgumentNullException(nameof(second));
            Proposition = proposition ?? throw new System.ArgumentNullException(nameof(proposition));
        }

        /// <summary>Gets the first claim.</summary>
        public TClaim First { get; }

        /// <summary>Gets the proposition they disagree about.</summary>
        public TProposition Proposition { get; }

        /// <summary>Gets the second claim.</summary>
        public TClaim Second { get; }
    }
}

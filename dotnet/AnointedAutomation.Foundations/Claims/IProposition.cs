// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// One entry in the shared vocabulary through which claims interact. The engine does not parse natural
    /// language; claims declare which propositions they assert and deny, and checking is set logic over these.
    /// </summary>
    public interface IProposition
    {
        /// <summary>Gets the vocabulary name; propositions are equal when their names match ordinally.</summary>
        string Id { get; }

        /// <summary>
        /// Gets whether observation or experiment from inside the universe can ever bear on the proposition.
        /// </summary>
        bool IsEmpiricallyTestable { get; }
    }
}

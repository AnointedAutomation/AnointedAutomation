// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A fruit of the Spirit (Galatians 5:22-23), naming which of the nine fruits it is.
    /// </summary>
    public interface IFruitOfTheSpirit
    {
        /// <summary>
        /// Gets the catalogued id of the fruit this type embodies.
        /// </summary>
        VirtueId Fruit { get; }
    }
}

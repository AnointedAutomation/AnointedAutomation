// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Repository.MySql.Tests
{
    /// <summary>
    /// Supplies a null for a non-nullable parameter, so a test can prove that the parameter rejects it. A dynamic
    /// local carries the null past the compiler's nullable analysis without a null literal or a suppression.
    /// </summary>
    internal static class NullArgument
    {
        /// <summary>
        /// Returns null typed as <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The parameter type that must reject null.</typeparam>
        /// <returns>A null reference.</returns>
        internal static T Of<T>()
            where T : class
        {
            dynamic? none = null;
            return Identity<T>(none);
        }

        private static T Identity<T>(T value)
        {
            return value;
        }
    }
}

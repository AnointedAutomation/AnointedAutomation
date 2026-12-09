// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance.Tests
{
    // This file is nullable-oblivious on purpose: a test that proves a guard clause throws must hand a null to a
    // parameter that is declared non-null, and this is the one place that does it, so no test needs the null-forgiving
    // operator.
#nullable disable
    /// <summary>
    /// Supplies the null that a guard-clause test passes to a non-nullable parameter.
    /// </summary>
    internal static class NullArgument
    {
        /// <summary>
        /// A null of the requested reference type.
        /// </summary>
        /// <typeparam name="T">The reference type.</typeparam>
        /// <returns>Null.</returns>
        public static T Of<T>() where T : class
        {
            return null;
        }

        /// <summary>
        /// Returns a text unchanged, with its nullability forgotten, so a test can pass a maybe-null text on.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <returns>The same text.</returns>
        public static string Text(string value)
        {
            return value;
        }
    }
#nullable restore
}

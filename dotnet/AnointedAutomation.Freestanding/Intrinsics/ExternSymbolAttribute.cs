// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Intrinsics
{
    /// <summary>
    /// Marks a method as an approved external symbol with the given linker name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public sealed class ExternSymbolAttribute : Attribute
    {
        /// <summary>
        /// The external symbol name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="name">The external symbol name.</param>
        public ExternSymbolAttribute(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Name = name;
        }
    }
}

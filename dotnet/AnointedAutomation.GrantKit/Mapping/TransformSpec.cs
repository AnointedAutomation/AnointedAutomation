// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One transform as a template writes it: a name and, when the transform takes one, its argument. A
    /// <c>percent</c> argument is a path, so it is parsed as well. Immutable.
    /// </summary>
    public sealed class TransformSpec
    {
        internal TransformSpec(string name, string? argument, DataPath? argumentPath)
        {
            Name = name;
            Argument = argument;
            ArgumentPath = argumentPath;
        }

        /// <summary>The transform name, one of <see cref="TransformRegistry.Names"/>.</summary>
        public string Name { get; }

        /// <summary>The raw argument text after the colon, or null when the transform takes no argument.</summary>
        public string? Argument { get; }

        /// <summary>The argument as a path, for <c>percent</c>, or null for every other transform.</summary>
        public DataPath? ArgumentPath { get; }

        /// <summary>Writes the transform as the template writes it, for example <c>currency:USD</c>.</summary>
        /// <returns>The canonical transform text.</returns>
        public override string ToString()
        {
            if (Argument == null)
            {
                return Name;
            }
            return Name + ":" + Argument;
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One parsed transform, written <c>name</c> or <c>name:argument</c> in a template, for example <c>sum</c>,
    /// <c>round:2</c> or <c>percent:programs[*].participants</c>. A template loader parses it, so an unknown name or a
    /// bad argument fails before a report is written. Create it with <see cref="TransformRegistry.Parse"/>.
    /// </summary>
    public sealed class TransformSpec
    {
        /// <summary>Creates a parsed transform. The registry checks every rule before it calls this.</summary>
        /// <param name="Name">The transform name. Not null.</param>
        /// <param name="Argument">The argument text after the colon, or null when the transform takes none.</param>
        /// <param name="ArgumentPath">The parsed denominator path of a percent, or null.</param>
        internal TransformSpec(string Name, string? Argument, DataPath? ArgumentPath)
        {
            this.Name = Name;
            this.Argument = Argument;
            this.ArgumentPath = ArgumentPath;
        }

        /// <summary>The transform name, for example <c>sum</c>.</summary>
        public string Name { get; }

        /// <summary>The argument text after the colon, or null when the transform takes none.</summary>
        public string? Argument { get; }

        /// <summary>The parsed denominator path of a percent, or null for every other transform.</summary>
        public DataPath? ArgumentPath { get; }
    }
}

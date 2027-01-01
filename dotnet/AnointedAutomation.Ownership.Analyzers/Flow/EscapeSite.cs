// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers.Flow
{
    /// <summary>
    /// Identifies the kind of ownership escape site.
    /// </summary>
    public enum EscapeSiteKind
    {
        /// <summary>
        /// The value escapes through a return statement.
        /// </summary>
        Return,

        /// <summary>
        /// The value escapes through a field store.
        /// </summary>
        FieldStore,

        /// <summary>
        /// The value escapes through a capture.
        /// </summary>
        Capture,

        /// <summary>
        /// The value escapes through an out parameter.
        /// </summary>
        OutParameter
    }

    /// <summary>
    /// Represents a site where ownership escapes.
    /// </summary>
    public sealed class EscapeSite
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EscapeSite" /> class.
        /// </summary>
        /// <param name="kind">The kind of escape site.</param>
        /// <param name="location">The source location.</param>
        public EscapeSite(EscapeSiteKind kind, Microsoft.CodeAnalysis.Location location)
        {
            Kind = kind;
            Location = location;
        }

        /// <summary>
        /// Gets the kind of escape site.
        /// </summary>
        public EscapeSiteKind Kind { get; }

        /// <summary>
        /// Gets the source location.
        /// </summary>
        public Microsoft.CodeAnalysis.Location Location { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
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
        /// The value escapes through a field, property, static or array element store.
        /// </summary>
        FieldStore,

        /// <summary>
        /// The value escapes through a capture by a lambda, anonymous method or non-static local function.
        /// </summary>
        Capture,

        /// <summary>
        /// The value escapes through an out or ref parameter.
        /// </summary>
        OutParameter,

        /// <summary>
        /// The value is passed to an unannotated parameter of a metadata method.
        /// </summary>
        MetadataCall
    }

    /// <summary>
    /// Identifies the provenance of a value that reaches an escape site.
    /// </summary>
    public enum EscapeValueKind
    {
        /// <summary>
        /// The value has no ownership provenance.
        /// </summary>
        None = 0,

        /// <summary>
        /// The value is derived from a lease.
        /// </summary>
        Lease,

        /// <summary>
        /// The value is an owner.
        /// </summary>
        Owner
    }

    /// <summary>
    /// Represents a site where ownership or a borrow escapes its scope.
    /// </summary>
    public sealed class EscapeSite
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EscapeSite"/> class.
        /// </summary>
        /// <param name="kind">The kind of escape site.</param>
        /// <param name="location">The source location.</param>
        /// <param name="valueKind">The provenance of the escaping value.</param>
        public EscapeSite(EscapeSiteKind kind, Location location, EscapeValueKind valueKind)
        {
            Kind = kind;
            Location = location;
            ValueKind = valueKind;
        }

        /// <summary>
        /// Gets or sets a value indicating whether an explicit ownership transfer accepts the escape.
        /// </summary>
        public bool IsAccepted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the value is a copy (unmanaged type or string).
        /// </summary>
        public bool IsCopy { get; set; }

        /// <summary>
        /// Gets the kind of escape site.
        /// </summary>
        public EscapeSiteKind Kind { get; }

        /// <summary>
        /// Gets the source location.
        /// </summary>
        public Location Location { get; }

        /// <summary>
        /// Gets or sets the operation that caused the escape.
        /// </summary>
        public IOperation? Operation { get; set; }

        /// <summary>
        /// Gets the provenance of the escaping value.
        /// </summary>
        public EscapeValueKind ValueKind { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// The result of an <see cref="OwnershipCell"/> call. The same values are returned by the freestanding cell and
    /// carried by <see cref="OwnershipViolationException"/> on the hosted path.
    /// </summary>
#pragma warning disable S1939 // The ownership contract fixes the underlying type as int.
    /// <summary>The outcome of an operation on owned or borrowed state.</summary>
    public enum OwnershipResult : int
#pragma warning restore S1939
    {
        /// <summary>The call succeeded and the cell changed state.</summary>
        Success = 0,

        /// <summary>The cell was already moved to a successor and cannot be used.</summary>
        Moved = 1,

        /// <summary>The cell was already released and cannot be used.</summary>
        Released = 2,

        /// <summary>At least one shared lease is open, so the call is refused.</summary>
        SharedLeaseActive = 3,

        /// <summary>An exclusive lease is open, so the call is refused.</summary>
        ExclusiveLeaseActive = 4,

        /// <summary>The lease generation does not match the cell, so the lease handle is stale.</summary>
        StaleLease = 5,

        /// <summary>No lease of the requested kind is open, so the lease handle is already released.</summary>
        LeaseReleased = 6,

        /// <summary>An argument is null, empty or otherwise not valid.</summary>
        InvalidArgument = 7,

        /// <summary>A counter reached its limit, so the call was refused instead of overflowing.</summary>
        OutOfBounds = 8,

        /// <summary>The lease handle names a lease of another kind.</summary>
        WrongMode = 9
    }
}

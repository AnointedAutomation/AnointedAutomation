// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// The snapshot could not be taken because the target has a cycle, exceeds the depth limit or holds a type that
    /// JSON cannot serialize, such as a delegate.
    /// </summary>
    public sealed class UnsupportedSnapshotException : Exception
    {
        /// <summary>
        /// Creates the exception with a message and the underlying serializer error.
        /// </summary>
        /// <param name="message">What could not be snapshotted and why.</param>
        /// <param name="inner">The serializer exception that caused the failure.</param>
        public UnsupportedSnapshotException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}

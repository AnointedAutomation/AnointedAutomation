// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// One required ownership validation error returned by <see cref="OwnershipValidation.Validate"/>.
    /// </summary>
    public sealed class OwnershipValidationError
    {
        /// <summary>
        /// Creates a validation error.
        /// </summary>
        /// <param name="id">The diagnostic id, for example AA1001 or AA1000 for an analysis failure.</param>
        /// <param name="message">The diagnostic message.</param>
        /// <param name="location">The source location of the error.</param>
        /// <param name="wasSuppressed">True when the diagnostic was suppressed by a pragma or a SuppressMessage attribute.</param>
        public OwnershipValidationError(string id, string message, Location location, bool wasSuppressed)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (location == null)
            {
                throw new ArgumentNullException(nameof(location));
            }

            Id = id;
            Message = message;
            Location = location;
            WasSuppressed = wasSuppressed;
        }

        /// <summary>The diagnostic id.</summary>
        public string Id { get; }

        /// <summary>The source location of the error.</summary>
        public Location Location { get; }

        /// <summary>The diagnostic message.</summary>
        public string Message { get; }

        /// <summary>True when the diagnostic was suppressed by a pragma or a SuppressMessage attribute.</summary>
        public bool WasSuppressed { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when a transformation recipe is invalid, a step fails, or input does not fit the declared schema or types.</summary>
    public sealed class TransformationException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A message with ids to act on; it must not contain raw business values.</param>
        public TransformationException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }

        /// <summary>Creates the exception with an inner cause.</summary>
        /// <param name="message">A message with ids to act on; it must not contain raw business values.</param>
        /// <param name="innerException">The inner cause.</param>
        public TransformationException(string message, Exception innerException)
            : base(message, innerException)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }

            if (innerException == null)
            {
                throw new ArgumentNullException(nameof(innerException));
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>Thrown when a join or aggregate would exceed the configured expansion limits, so the run stops bounded.</summary>
    public sealed class TransformationLimitExceededException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A message naming the step and the limit.</param>
        public TransformationLimitExceededException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }
}

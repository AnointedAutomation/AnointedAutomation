// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>One lookup issue with a key hash only, never the raw business key.</summary>
    public sealed class LookupIssue
    {
        /// <summary>Creates a lookup issue.</summary>
        /// <param name="stepName">Step name.</param>
        /// <param name="keyHash">SHA-256 hex hash of the composite lookup key.</param>
        /// <param name="reasonCode">Machine code: missing-key, ambiguous-key or ambiguous-right-key.</param>
        /// <param name="affectedLeftRows">Left rows affected.</param>
        /// <param name="affectedRightRows">Right rows affected.</param>
        public LookupIssue(string stepName, string keyHash, string reasonCode, int affectedLeftRows, int affectedRightRows)
        {
            if (string.IsNullOrWhiteSpace(stepName))
            {
                throw new ArgumentException("The step name must not be empty.", nameof(stepName));
            }

            if (string.IsNullOrWhiteSpace(keyHash))
            {
                throw new ArgumentException("The key hash must not be empty.", nameof(keyHash));
            }

            if (string.IsNullOrWhiteSpace(reasonCode))
            {
                throw new ArgumentException("The reason code must not be empty.", nameof(reasonCode));
            }

            AffectedLeftRows = affectedLeftRows;
            AffectedRightRows = affectedRightRows;
            KeyHash = keyHash;
            ReasonCode = reasonCode;
            StepName = stepName;
        }

        /// <summary>Gets affected left rows.</summary>
        public int AffectedLeftRows { get; }

        /// <summary>Gets affected right rows.</summary>
        public int AffectedRightRows { get; }

        /// <summary>Gets the key hash.</summary>
        public string KeyHash { get; }

        /// <summary>Gets the reason code.</summary>
        public string ReasonCode { get; }

        /// <summary>Gets the step name.</summary>
        public string StepName { get; }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>One validation finding with a stable code and a safe message.</summary>
    public sealed class PlanFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Finding code.</param>
        /// <param name="severity">Severity.</param>
        /// <param name="dimension">Schema dimension.</param>
        /// <param name="subject">The field, object or path the finding is about; never a raw value.</param>
        /// <param name="message">Safe message.</param>
        public PlanFinding(PlanFindingCode code, PlanFindingSeverity severity, MigrationDimension dimension, string subject, string message)
        {
            if (code == PlanFindingCode.Unknown) { throw new ArgumentException("The finding code must be specified.", nameof(code)); }
            if (severity == PlanFindingSeverity.Unknown) { throw new ArgumentException("The finding severity must be specified.", nameof(severity)); }
            if (dimension == MigrationDimension.Unknown) { throw new ArgumentException("The finding dimension must be specified.", nameof(dimension)); }
            if (string.IsNullOrWhiteSpace(subject)) { throw new ArgumentException("The finding subject must not be empty.", nameof(subject)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The finding message must not be empty.", nameof(message)); }
            Code = code;
            Dimension = dimension;
            Message = message;
            Severity = severity;
            Subject = subject;
        }

        /// <summary>Gets the finding code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public PlanFindingCode Code { get; }

        /// <summary>Gets the schema dimension.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public MigrationDimension Dimension { get; }

        /// <summary>Gets the safe message.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Message { get; }

        /// <summary>Gets the severity.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public PlanFindingSeverity Severity { get; }

        /// <summary>Gets the field, object or path the finding is about.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Subject { get; }
    }
}

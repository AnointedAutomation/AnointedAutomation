// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// One reviewer decision applied to a matched record group. Evidence lists field names only, never personal
    /// values, so logs stay free of personal data.
    /// </summary>
    public sealed class EntityDecision
    {
        /// <summary>
        /// Creates a reviewer decision.
        /// </summary>
        /// <param name="recordId">The source id of the record the decision applies to.</param>
        /// <param name="groupId">The group the record belongs to.</param>
        /// <param name="decision">The reviewer decision; must not be Unknown.</param>
        /// <param name="reasonCode">The stable non-empty reason code for the decision.</param>
        /// <param name="survivorId">The chosen survivor source id when the decision is Accept, or null otherwise.</param>
        /// <param name="evidenceFieldNames">The field names that drove the decision; values are not recorded.</param>
        /// <param name="decidedAt">When the decision was made.</param>
        /// <exception cref="ArgumentNullException"><paramref name="recordId"/>, <paramref name="groupId"/>, <paramref name="reasonCode"/> or <paramref name="evidenceFieldNames"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="recordId"/>, <paramref name="groupId"/> or <paramref name="reasonCode"/> is empty or white space, or <paramref name="decision"/> is Unknown.</exception>
        public EntityDecision(
            string recordId,
            string groupId,
            ReviewDecision decision,
            string reasonCode,
            string? survivorId,
            IReadOnlyList<string> evidenceFieldNames,
            DateTimeOffset decidedAt)
        {
            ValidateRecordId(recordId);
            ValidateGroupId(groupId);
            ValidateDecision(decision);
            ValidateReasonCode(reasonCode);
            ValidateEvidenceFieldNames(evidenceFieldNames);

            RecordId = recordId;
            GroupId = groupId;
            Decision = decision;
            ReasonCode = reasonCode;
            SurvivorId = survivorId;
            EvidenceFieldNames = CopyEvidenceFieldNames(evidenceFieldNames);
            DecidedAt = decidedAt;
        }

        /// <summary>Gets when the decision was made.</summary>
        public DateTimeOffset DecidedAt { get; }

        /// <summary>Gets the reviewer decision.</summary>
        public ReviewDecision Decision { get; }

        /// <summary>Gets the field names that drove the decision; values are not recorded.</summary>
        public IReadOnlyList<string> EvidenceFieldNames { get; }

        /// <summary>Gets the group the record belongs to.</summary>
        public string GroupId { get; }

        /// <summary>Gets the reason code for the decision.</summary>
        public string ReasonCode { get; }

        /// <summary>Gets the source id of the record the decision applies to.</summary>
        public string RecordId { get; }

        /// <summary>Gets the chosen survivor source id when the decision is Accept, or null otherwise.</summary>
        public string? SurvivorId { get; }

        private static List<string> CopyEvidenceFieldNames(IReadOnlyList<string> evidenceFieldNames)
        {
            List<string> copy = new List<string>(evidenceFieldNames.Count);
            foreach (string evidenceFieldName in evidenceFieldNames)
            {
                if (object.ReferenceEquals(evidenceFieldName, null))
                {
                    throw new ArgumentNullException(nameof(evidenceFieldNames), "The evidence field names hold a null entry.");
                }

                if (string.IsNullOrWhiteSpace(evidenceFieldName))
                {
                    throw new ArgumentException("An evidence field name must not be empty or white space.", nameof(evidenceFieldNames));
                }

                copy.Add(evidenceFieldName);
            }

            return copy;
        }

        private static void ValidateDecision(ReviewDecision decision)
        {
            if (decision == ReviewDecision.Unknown)
            {
                throw new ArgumentException("The reviewer decision must be specified.", nameof(decision));
            }
        }

        private static void ValidateEvidenceFieldNames(IReadOnlyList<string> evidenceFieldNames)
        {
            if (object.ReferenceEquals(evidenceFieldNames, null))
            {
                throw new ArgumentNullException(nameof(evidenceFieldNames));
            }
        }

        private static void ValidateGroupId(string groupId)
        {
            if (object.ReferenceEquals(groupId, null))
            {
                throw new ArgumentNullException(nameof(groupId));
            }

            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new ArgumentException("The group id must not be empty or white space, but it is '" + groupId + "'.", nameof(groupId));
            }
        }

        private static void ValidateReasonCode(string reasonCode)
        {
            if (object.ReferenceEquals(reasonCode, null))
            {
                throw new ArgumentNullException(nameof(reasonCode));
            }

            if (string.IsNullOrWhiteSpace(reasonCode))
            {
                throw new ArgumentException("The reason code must not be empty or white space, but it is '" + reasonCode + "'.", nameof(reasonCode));
            }
        }

        private static void ValidateRecordId(string recordId)
        {
            if (object.ReferenceEquals(recordId, null))
            {
                throw new ArgumentNullException(nameof(recordId));
            }

            if (string.IsNullOrWhiteSpace(recordId))
            {
                throw new ArgumentException("The record id must not be empty or white space, but it is '" + recordId + "'.", nameof(recordId));
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One thing a map or a trim found: its code, how much it matters, the field it names, where the text came from and
    /// what happened. Immutable, and written to JSON with the code and the severity in their dashed or lower-case form.
    /// </summary>
    public sealed class MappingFinding
    {
        private readonly List<string> _removedSegments;

        /// <summary>Creates a finding that removed no text.</summary>
        /// <param name="code">What was found, one of <see cref="FindingCodes"/>. Not blank.</param>
        /// <param name="severity">How much it matters. Not <see cref="FindingSeverity.Unknown"/>.</param>
        /// <param name="message">What happened, for a person to read. Not blank.</param>
        /// <param name="fieldId">The template field, or null when the finding is not about one field.</param>
        /// <param name="path">The program-data path or the bank tag, or null when the finding is not about one.</param>
        /// <exception cref="ArgumentException">The code or the message is blank, or the severity is
        /// <see cref="FindingSeverity.Unknown"/>.</exception>
        public MappingFinding(
            string code,
            FindingSeverity severity,
            string message,
            string? fieldId,
            string? path)
        {
            _removedSegments = new List<string>();
            Set(code, severity, message, fieldId, path);
        }

        /// <summary>Creates a finding that lists the text a limit removed.</summary>
        /// <param name="code">What was found, one of <see cref="FindingCodes"/>. Not blank.</param>
        /// <param name="severity">How much it matters. Not <see cref="FindingSeverity.Unknown"/>.</param>
        /// <param name="message">What happened, for a person to read. Not blank.</param>
        /// <param name="fieldId">The template field, or null when the finding is not about one field.</param>
        /// <param name="path">The program-data path or the bank tag, or null when the finding is not about one.</param>
        /// <param name="removedSegments">The exact substrings the limit removed, in order. Not null.</param>
        /// <exception cref="ArgumentException">The code or the message is blank, or the severity is
        /// <see cref="FindingSeverity.Unknown"/>.</exception>
        /// <exception cref="ArgumentNullException">The removed segment list is null.</exception>
        public MappingFinding(
            string code,
            FindingSeverity severity,
            string message,
            string? fieldId,
            string? path,
            IReadOnlyList<string> removedSegments)
        {
            if (removedSegments == null)
            {
                throw new ArgumentNullException(nameof(removedSegments));
            }
            _removedSegments = new List<string>(removedSegments);
            Set(code, severity, message, fieldId, path);
        }

        /// <summary>The code of what was found, one of <see cref="FindingCodes"/>.</summary>
        public string code { get; private set; } = string.Empty;

        /// <summary>The code of what was found, the name the renderers use.</summary>
        public string Code { get { return code; } }

        /// <summary>How much the finding matters.</summary>
        public FindingSeverity severity { get; private set; }

        /// <summary>The template field the finding names, or null.</summary>
        public string? FieldId { get; private set; }

        /// <summary>The program-data path or the bank tag the text came from, or null.</summary>
        public string? Path { get; private set; }

        /// <summary>What happened, for a person to read.</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>The exact substrings a limit removed, in order; empty when it removed nothing.</summary>
        public IReadOnlyList<string> RemovedSegments { get { return _removedSegments.AsReadOnly(); } }

        /// <summary>Renders the finding as <c>[Severity] Code: Message (FieldId)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = string.IsNullOrWhiteSpace(FieldId) ? string.Empty : " (" + FieldId + ")";
            return "[" + severity + "] " + code + ": " + Message + suffix;
        }

        /// <summary>The severity as JSON writes it.</summary>
        /// <param name="severity">The severity to name.</param>
        /// <returns><c>info</c>, <c>warning</c> or <c>error</c>.</returns>
        /// <exception cref="ArgumentException">The severity is not one of the severities.</exception>
        public static string WireName(FindingSeverity severity)
        {
            if (severity == FindingSeverity.Info)
            {
                return "info";
            }
            if (severity == FindingSeverity.Warning)
            {
                return "warning";
            }
            if (severity == FindingSeverity.Error)
            {
                return "error";
            }
            throw new ArgumentException("A finding severity is Info, Warning or Error.", nameof(severity));
        }

        private void Set(
            string code,
            FindingSeverity severity,
            string message,
            string? fieldId,
            string? path)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("A finding names its code.", nameof(code));
            }
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A finding says what happened.", nameof(message));
            }
            if (severity == FindingSeverity.Unknown)
            {
                throw new ArgumentException(
                    "A finding says how much it matters: Info, Warning or Error.",
                    nameof(severity));
            }
            this.code = code;
            this.severity = severity;
            Message = message;
            FieldId = fieldId;
            Path = path;
        }
    }
}

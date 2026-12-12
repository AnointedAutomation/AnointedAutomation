// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// How much a <see cref="MappingFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); it is never produced by a run.
    /// </summary>
    public enum FindingSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not stop the report.</summary>
        Warning = 2,

        /// <summary>The report cannot be correct until this is fixed.</summary>
        Error = 3,
    }

    /// <summary>
    /// One result of a mapping or trimming run: a stable code, a severity, a human message, the field it concerns and,
    /// when known, the source path. A normal outcome is a finding, never an exception.
    /// </summary>
    public sealed class MappingFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="Code">A stable code from <see cref="FindingCodes"/>. Not blank.</param>
        /// <param name="severity">How much it matters. <see cref="FindingSeverity.None"/> is rejected.</param>
        /// <param name="Message">A human readable explanation. Not blank.</param>
        /// <param name="FieldId">The template field it concerns, when there is one.</param>
        /// <param name="Path">The program data path it concerns, when there is one.</param>
        /// <exception cref="ArgumentException">The code or message is blank, or the severity is None.</exception>
        public MappingFinding(string Code, FindingSeverity severity, string Message, string? FieldId, string? Path)
        {
            if (string.IsNullOrWhiteSpace(Code))
            {
                throw new ArgumentException("A finding needs a code.", nameof(Code));
            }
            if (severity == FindingSeverity.None)
            {
                throw new ArgumentException("A finding needs a severity.", nameof(severity));
            }
            if (string.IsNullOrWhiteSpace(Message))
            {
                throw new ArgumentException("A finding needs a message.", nameof(Message));
            }
            this.Code = Code;
            this.severity = severity;
            this.Message = Message;
            this.FieldId = FieldId;
            this.Path = Path;
        }

        /// <summary>The stable code, for example <c>missing-required</c>.</summary>
        public string Code { get; }

        /// <summary>How much the finding matters.</summary>
        public FindingSeverity severity { get; }

        /// <summary>A human readable explanation.</summary>
        public string Message { get; }

        /// <summary>The template field it concerns, when there is one.</summary>
        public string? FieldId { get; }

        /// <summary>The program data path it concerns, when there is one.</summary>
        public string? Path { get; }

        /// <summary>Renders the finding as <c>[Severity] Code: Message (FieldId)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = string.IsNullOrWhiteSpace(FieldId) ? string.Empty : " (" + FieldId + ")";
            return "[" + severity + "] " + Code + ": " + Message + suffix;
        }
    }
}

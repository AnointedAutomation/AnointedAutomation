// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// The severity of a <see cref="QualityFinding"/>. <see cref="None"/> means no finding; a finding always carries
    /// one of the other severities.
    /// </summary>
    public enum QualitySeverity
    {
        /// <summary>No severity; used as the enum default, not on an actual finding.</summary>
        None = 0,

        /// <summary>An informational finding.</summary>
        Info = 1,

        /// <summary>A warning finding.</summary>
        Warning = 2,

        /// <summary>An error finding.</summary>
        Error = 3,

        /// <summary>A check timed out while evaluating the field.</summary>
        CheckTimeout = 4
    }

    /// <summary>
    /// One result of running a field check: the check and field it applies to, a code, a message and a severity.
    /// </summary>
    public sealed class QualityFinding
    {
        /// <summary>Gets the name of the check that produced this finding.</summary>
        public string Check { get; }

        /// <summary>Gets the field this finding applies to.</summary>
        public string Field { get; }

        /// <summary>Gets a stable code for this kind of finding.</summary>
        public string Code { get; }

        /// <summary>Gets a human readable message for this finding.</summary>
        public string Message { get; }

        /// <summary>Gets the severity of this finding.</summary>
        public QualitySeverity Severity { get; }

        /// <summary>
        /// Creates a finding.
        /// </summary>
        /// <param name="check">The name of the check that produced the finding.</param>
        /// <param name="field">The field the finding applies to.</param>
        /// <param name="code">A stable code for this kind of finding.</param>
        /// <param name="message">A human readable message.</param>
        /// <param name="severity">The severity of the finding.</param>
        /// <exception cref="ArgumentNullException">Any string argument is null.</exception>
        public QualityFinding(string check, string field, string code, string message, QualitySeverity severity)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            Check = check;
            Field = field;
            Code = code;
            Message = message;
            Severity = severity;
        }
    }
}

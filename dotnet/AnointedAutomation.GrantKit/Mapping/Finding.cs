// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One thing a map found wrong or worth a look: the field, where its text came from, what happened and the text a
    /// limit removed. Immutable, and written to JSON with the code in its dashed form, for example <c>over-limit</c>.
    /// </summary>
    public sealed class Finding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">What the map found. Not <see cref="FindingCode.Unknown"/>.</param>
        /// <param name="fieldId">The id of the template field.</param>
        /// <param name="path">The program-data path or the tag the field reads, for example <c>tag:mission</c>.</param>
        /// <param name="message">What happened, for a person to read.</param>
        /// <param name="removedText">The text a limit removed, or null when it removed nothing.</param>
        /// <exception cref="ArgumentNullException">The field id, the path or the message is null.</exception>
        /// <exception cref="ArgumentException">The code is <see cref="FindingCode.Unknown"/>.</exception>
        public Finding(FindingCode code, string fieldId, string path, string message, string? removedText)
        {
            if (fieldId == null)
            {
                throw new ArgumentNullException(nameof(fieldId));
            }
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }
            if (code == FindingCode.Unknown)
            {
                throw new ArgumentException("A finding names what the map found.", nameof(code));
            }
            this.code = code;
            FieldId = fieldId;
            Path = path;
            Message = message;
            RemovedText = removedText;
        }

        /// <summary>What the map found.</summary>
        public FindingCode code { get; }

        /// <summary>The id of the template field.</summary>
        public string FieldId { get; }

        /// <summary>The program-data path or the tag the field reads.</summary>
        public string Path { get; }

        /// <summary>What happened, for a person to read.</summary>
        public string Message { get; }

        /// <summary>The text a limit removed, or null when it removed nothing.</summary>
        public string? RemovedText { get; }

        /// <summary>The code as JSON writes it.</summary>
        /// <param name="code">The code to name.</param>
        /// <returns>The dashed name, for example <c>missing-required</c>.</returns>
        /// <exception cref="ArgumentException">The code is not one of the codes.</exception>
        public static string WireName(FindingCode code)
        {
            if (code == FindingCode.MissingRequired)
            {
                return "missing-required";
            }
            if (code == FindingCode.PathNotFound)
            {
                return "path-not-found";
            }
            if (code == FindingCode.TypeMismatch)
            {
                return "type-mismatch";
            }
            if (code == FindingCode.OverLimit)
            {
                return "over-limit";
            }
            if (code == FindingCode.StaleAnswer)
            {
                return "stale-answer";
            }
            throw new ArgumentException("A finding code is one of the codes.", nameof(code));
        }
    }
}

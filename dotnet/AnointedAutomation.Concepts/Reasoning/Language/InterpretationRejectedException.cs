// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;

namespace AnointedAutomation.Concepts.Reasoning.Language
{
    /// <summary>
    /// A line and byte position in a malformed reply, kept as numbers so no reply text enters a log.
    /// </summary>
    public readonly struct ReplyPosition : IEquatable<ReplyPosition>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ReplyPosition"/> struct.
        /// </summary>
        /// <param name="line">The zero-based line number.</param>
        /// <param name="bytePosition">The zero-based byte position in the line.</param>
        public ReplyPosition(long line, long bytePosition)
        {
            Line = line;
            BytePosition = bytePosition;
        }

        /// <summary>The zero-based byte position in the line.</summary>
        public long BytePosition { get; }

        /// <summary>The zero-based line number.</summary>
        public long Line { get; }

        /// <summary>Value equality.</summary>
        /// <param name="other">The other position.</param>
        /// <returns>True when both numbers match.</returns>
        public bool Equals(ReplyPosition other) =>
            Line == other.Line && BytePosition == other.BytePosition;

        /// <summary>Value equality.</summary>
        /// <param name="obj">The other object.</param>
        /// <returns>True when it is an equal position.</returns>
        public override bool Equals(object? obj)
        {
            ReplyPosition? other = obj as ReplyPosition?;
            return other.HasValue && Equals(other.Value);
        }

        /// <summary>Hash code over both numbers.</summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode() => HashCode.Combine(Line, BytePosition);
    }

    /// <summary>
    /// Thrown when a language model reply is not a valid <see cref="Interpretation"/>. The reply is
    /// rejected whole; it is never patched or partly accepted. <see cref="Exception.Message"/> and
    /// <see cref="Reason"/> contain only the rejection code and a schema field name, never reply text.
    /// </summary>
    public sealed class InterpretationRejectedException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="InterpretationRejectedException"/> class.
        /// Kept for outside callers; nothing in this library uses it. Sets <see cref="Code"/> to
        /// <see cref="RejectionCode.Unknown"/>.
        /// </summary>
        /// <param name="reason">Why the reply was rejected.</param>
        /// <param name="reply">The raw reply, kept in full.</param>
        /// <param name="inner">The underlying parse or validation error, or null when there is none.</param>
        public InterpretationRejectedException(string reason, string reply, Exception? inner)
            : base("Language model reply rejected: " + reason, inner)
        {
            Code = RejectionCode.Unknown;
            Field = string.Empty;
            Reason = reason;
            Reply = reply;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="InterpretationRejectedException"/> class.
        /// <see cref="Reason"/> and <see cref="Exception.Message"/> are built only from the code and
        /// the schema field name. No inner exception is attached.
        /// </summary>
        /// <param name="code">The stable rejection code.</param>
        /// <param name="field">The schema field name, never a value from the model.</param>
        /// <param name="reply">The raw reply, kept in full.</param>
        public InterpretationRejectedException(RejectionCode code, string field, string reply)
            : base("Language model reply rejected: " + BuildReason(code, field))
        {
            Code = code;
            Field = field;
            Reason = BuildReason(code, field);
            Reply = reply;
        }

        /// <summary>
        /// The stable rejection code.
        /// </summary>
        public RejectionCode Code { get; }

        /// <summary>
        /// The schema field name the rejection names, or the empty string when unknown.
        /// </summary>
        public string Field { get; }

        /// <summary>
        /// The line and byte position in malformed JSON, or null when not a JSON error.
        /// </summary>
        public ReplyPosition? Position { get; internal set; }

        /// <summary>
        /// Why the reply was rejected. Built only from <see cref="Code"/> and <see cref="Field"/>.
        /// </summary>
        public string Reason { get; }

        /// <summary>
        /// The raw reply text, in full. It may hold private text and must not be logged.
        /// </summary>
        public string Reply { get; }

        internal bool Logged { get; set; }

        private static string BuildReason(RejectionCode code, string field)
        {
            const string FieldLabel = "field '";
            switch (code)
            {
                case RejectionCode.EmptyReply:
                    return FieldLabel + field + "' is empty.";
                case RejectionCode.MalformedJson:
                    return FieldLabel + field + "' is malformed JSON.";
                case RejectionCode.WrongFields:
                    return FieldLabel + field + "' is missing, extra, repeated or of the wrong type.";
                case RejectionCode.InvalidChoice:
                    return FieldLabel + field + "' has an invalid choice.";
                case RejectionCode.InvalidNumber:
                    return FieldLabel + field + "' has an invalid number.";
                case RejectionCode.BlankField:
                    return FieldLabel + field + "' is blank.";
                case RejectionCode.InvalidReference:
                    return FieldLabel + field + "' has an invalid Scripture reference.";
                case RejectionCode.OutOfRange:
                    return FieldLabel + field + "' is out of range.";
                default:
                    return FieldLabel + field + "' was rejected.";
            }
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What one transform did with one set of values. 0 is <see cref="None"/>, the unset value; a real outcome is
    /// <see cref="Value"/>, <see cref="NoValue"/> or <see cref="TypeMismatch"/>.
    /// </summary>
    public enum TransformStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The transform wrote a text.</summary>
        Value = 1,

        /// <summary>There is no value to write, so the report leaves the field empty.</summary>
        NoValue = 2,

        /// <summary>The values have the wrong shape for the transform, so the mapper reports a type-mismatch finding.</summary>
        TypeMismatch = 3,
    }

    /// <summary>
    /// The result of one transform: the status, the text when it wrote one, and a plain message when it wrote none. A
    /// value of the wrong shape is this outcome, never an exception, because it is a normal finding for a run.
    /// </summary>
    public sealed class TransformOutcome
    {
        /// <summary>Creates an outcome.</summary>
        /// <param name="status">The status. <see cref="TransformStatus.None"/> is rejected.</param>
        /// <param name="Text">The text a <see cref="TransformStatus.Value"/> carries, otherwise null.</param>
        /// <param name="Message">The message a <see cref="TransformStatus.NoValue"/> or <see cref="TransformStatus.TypeMismatch"/> carries, otherwise null.</param>
        /// <exception cref="ArgumentException">The status is unset or unknown, or the text or message does not match it.</exception>
        public TransformOutcome(TransformStatus status, string? Text, string? Message)
        {
            if (status == TransformStatus.None || !Enum.IsDefined(typeof(TransformStatus), status))
            {
                throw new ArgumentException("A transform outcome carries a status other than None.", nameof(status));
            }
            if (status == TransformStatus.Value)
            {
                if (Text == null)
                {
                    throw new ArgumentException("An outcome with a value carries its text.", nameof(Text));
                }
            }
            else if (string.IsNullOrWhiteSpace(Message))
            {
                throw new ArgumentException("An outcome with no text says why.", nameof(Message));
            }

            this.status = status;
            this.Text = Text;
            this.Message = Message;
        }

        /// <summary>Why the transform wrote no text, or null when it wrote one.</summary>
        public string? Message { get; }

        /// <summary>The status of the transform.</summary>
        public TransformStatus status { get; }

        /// <summary>The transformed text, or null when the transform wrote none.</summary>
        public string? Text { get; }
    }
}

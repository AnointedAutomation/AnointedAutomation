// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One value a detector found in a prompt: where it starts and how long it is, which detector found it, its
    /// category and how sure the signal is. A detection never holds the detected text, so it can be logged or passed
    /// to a strategy without carrying a raw value. <see cref="Strictness"/> is a number the detector sets, so two
    /// detections of the same span can be ordered without a table of categories: the higher number wins.
    /// </summary>
    public sealed class Detection
    {
        /// <summary>Creates a detection.</summary>
        /// <param name="category">The category of the value, for example <c>email</c>, <c>ssn</c> or <c>pastoral-care</c>. Not null or blank.</param>
        /// <param name="detectorId">The stable id of the detector, for example <c>pii.email</c>. Not null or blank.</param>
        /// <param name="start">The 0-based offset of the value in the prompt. Not negative.</param>
        /// <param name="length">The length of the value in characters. At least 1.</param>
        /// <param name="confidence">How sure the signal is, from 0 to 1.</param>
        /// <param name="strictness">The tie-break rank the detector gives its category. 0 or more.</param>
        /// <exception cref="ArgumentException">
        /// The category or the detector id is blank, the start is negative, the length is below 1, the confidence is
        /// not a number from 0 to 1, or the strictness is negative.
        /// </exception>
        public Detection(string category, string detectorId, int start, int length, double confidence, int strictness)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException("A detection needs its category, for example email or ssn.", nameof(category));
            }
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("A detection needs the id of the detector that found it.", nameof(detectorId));
            }
            if (start < 0)
            {
                throw new ArgumentException("A detection start is 0-based.", nameof(start));
            }
            if (length < 1)
            {
                throw new ArgumentException("A detection covers at least one character.", nameof(length));
            }
            if (double.IsNaN(confidence) || confidence < 0.0 || confidence > 1.0)
            {
                throw new ArgumentException("A detection confidence is a number from 0 to 1.", nameof(confidence));
            }
            if (strictness < 0)
            {
                throw new ArgumentException("A detection strictness is 0 or more.", nameof(strictness));
            }

            this.Category = category;
            this.DetectorId = detectorId;
            this.Start = start;
            this.Length = length;
            this.Confidence = confidence;
            this.Strictness = strictness;
        }

        /// <summary>The category of the value, for example <c>email</c>, <c>ssn</c> or <c>pastoral-care</c>.</summary>
        public string Category { get; }

        /// <summary>The stable id of the detector that found the value, for example <c>pii.email</c>.</summary>
        public string DetectorId { get; }

        /// <summary>The 0-based offset of the value in the prompt.</summary>
        public int Start { get; }

        /// <summary>The length of the value in characters.</summary>
        public int Length { get; }

        /// <summary>How sure the signal is, from 0 to 1.</summary>
        public double Confidence { get; }

        /// <summary>The tie-break rank the detector gives its category; a higher number wins an equal span.</summary>
        public int Strictness { get; }
    }
}

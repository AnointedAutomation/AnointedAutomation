// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One value a detector found in a prompt: where it starts and how long it is, which detector found it, its
    /// category, the detected text and how sure the signal is. Every detector reports this one type, so a team adds a
    /// detector and the guard masks what it reports with no other change. A detection is a typed result, never an
    /// exception; an invalid span is a detector bug and is rejected with an <see cref="ArgumentException"/>.
    /// </summary>
    public sealed class Detection
    {
        /// <summary>Creates a detection whose signal is certain of the value.</summary>
        /// <param name="detectorId">The stable id of the detector, for example <c>email</c>. Not null or blank.</param>
        /// <param name="category">The category of the value. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="start">The 0-based offset of the value in the prompt. Not negative.</param>
        /// <param name="length">The length of the value in characters. At least 1.</param>
        /// <param name="value">
        /// The detected text, exactly as it appears in the prompt. Not null or blank, and its length must equal
        /// <paramref name="length"/>. Never write this value to a log, an audit record or an exception.
        /// </param>
        /// <remarks>
        /// The confidence is 1.0: a detector that uses this constructor reports only what its own rule proves. A
        /// heuristic detector uses the constructor that takes a confidence.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// The detector id or the value is blank, the category is <see cref="RedactionCategory.None"/>, the start is
        /// negative, the length is below 1, or the value length differs from the length.
        /// </exception>
        public Detection(string detectorId, RedactionCategory category, int start, int length, string value)
            : this(detectorId, category, start, length, value, 1.0)
        {
        }

        /// <summary>Creates a detection with the confidence of the signal that found it.</summary>
        /// <param name="detectorId">The stable id of the detector. Not null or blank.</param>
        /// <param name="category">The category of the value. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="start">The 0-based offset of the value in the prompt. Not negative.</param>
        /// <param name="length">The length of the value in characters. At least 1.</param>
        /// <param name="value">
        /// The detected text, exactly as it appears in the prompt. Not null or blank, and its length must equal
        /// <paramref name="length"/>. Never write this value to a log, an audit record or an exception.
        /// </param>
        /// <param name="confidence">
        /// How sure the signal is, from 0 to 1. A caller can drop a detection below the policy's <c>minConfidence</c>
        /// knob.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The detector id or the value is blank, the category is <see cref="RedactionCategory.None"/>, the start is
        /// negative, the length is below 1, the value length differs from the length, or the confidence is below 0 or
        /// above 1.
        /// </exception>
        public Detection(
            string detectorId,
            RedactionCategory category,
            int start,
            int length,
            string value,
            double confidence)
        {
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("A detection needs the id of the detector that found it.", nameof(detectorId));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("A detection needs a category.", nameof(category));
            }
            if (start < 0)
            {
                throw new ArgumentException("A detection start is 0-based.", nameof(start));
            }
            if (length < 1)
            {
                throw new ArgumentException("A detection covers at least one character.", nameof(length));
            }
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("A detection needs the detected value.", nameof(value));
            }
            if (value.Length != length)
            {
                throw new ArgumentException("A detection value must be as long as the length it reports.", nameof(value));
            }
            if (double.IsNaN(confidence) || confidence < 0.0 || confidence > 1.0)
            {
                throw new ArgumentException("A detection confidence is a number from 0 to 1.", nameof(confidence));
            }

            DetectorId = detectorId;
            this.category = category;
            this.start = start;
            this.length = length;
            Value = value;
            this.confidence = confidence;
        }

        /// <summary>The category of the value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public RedactionCategory category { get; }

        /// <summary>
        /// How sure the signal is, from 0 to 1. A gazetteer name is 0.95, a name after a title is 0.80, a guessed
        /// capitalised sequence is 0.50, a street address is 0.85 and a PO box is 0.90; a pattern detector that uses
        /// the five-argument constructor reports 1.0.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public double confidence { get; }

        /// <summary>The stable id of the detector that found the value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string DetectorId { get; }

        /// <summary>The length of the value in characters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int length { get; }

        /// <summary>The 0-based offset of the value in the prompt.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int start { get; }

        /// <summary>The detected text itself. Never write it to a log, an audit record or an exception.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Value { get; }
    }
}

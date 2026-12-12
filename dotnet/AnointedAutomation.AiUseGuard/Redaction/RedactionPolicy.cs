// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// What one <see cref="RedactionEngine"/> run uses: the detectors to run, the mask style every category gets, the
    /// minimum confidence a detection needs to be masked, and the categories whose style differs from the default.
    /// Every value is required or has a stated default, and an invalid policy is rejected when it is built, so a run
    /// never guesses.
    /// </summary>
    public sealed class RedactionPolicy
    {
        private readonly List<IPiiDetector> _detectors;
        private readonly Dictionary<RedactionCategory, RedactionMaskStyle> _categoryStyles;

        /// <summary>Creates a policy that masks every detection and gives every category the same style.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; may be empty.</param>
        /// <param name="maskStyle">The style of every category. <see cref="RedactionMaskStyle.None"/> is rejected.</param>
        /// <exception cref="ArgumentException">
        /// The detectors are null, an entry is null, or the style is <see cref="RedactionMaskStyle.None"/>.
        /// </exception>
        public RedactionPolicy(IReadOnlyList<IPiiDetector> detectors, RedactionMaskStyle maskStyle)
            : this(detectors, maskStyle, 0.0, null)
        {
        }

        /// <summary>Creates a policy with a minimum confidence and one style for every category.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; may be empty.</param>
        /// <param name="maskStyle">The style of every category. <see cref="RedactionMaskStyle.None"/> is rejected.</param>
        /// <param name="minConfidence">The least confidence a detection needs, from 0 to 1. 0 keeps every detection.</param>
        /// <exception cref="ArgumentException">
        /// The detectors are null, an entry is null, the style is <see cref="RedactionMaskStyle.None"/>, or the
        /// minimum confidence is not a number from 0 to 1.
        /// </exception>
        public RedactionPolicy(IReadOnlyList<IPiiDetector> detectors, RedactionMaskStyle maskStyle, double minConfidence)
            : this(detectors, maskStyle, minConfidence, null)
        {
        }

        /// <summary>Creates a policy and gives some categories a style of their own.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; may be empty.</param>
        /// <param name="maskStyle">
        /// The style of every category that has no entry in <paramref name="categoryStyles"/>.
        /// <see cref="RedactionMaskStyle.None"/> is rejected.
        /// </param>
        /// <param name="minConfidence">The least confidence a detection needs, from 0 to 1. 0 keeps every detection.</param>
        /// <param name="categoryStyles">
        /// The styles that differ from the default. Null means no exceptions; an entry may not be
        /// <see cref="RedactionCategory.None"/> and its style may not be <see cref="RedactionMaskStyle.None"/>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The detectors are null, an entry is null, the style is <see cref="RedactionMaskStyle.None"/>, the minimum
        /// confidence is not a number from 0 to 1, or an exception names an undetermined category or style.
        /// </exception>
        public RedactionPolicy(
            IReadOnlyList<IPiiDetector> detectors,
            RedactionMaskStyle maskStyle,
            double minConfidence,
            IReadOnlyDictionary<RedactionCategory, RedactionMaskStyle>? categoryStyles)
        {
            if (detectors == null)
            {
                throw new ArgumentException("A policy needs its detectors; use an empty one for none.", nameof(detectors));
            }
            if (maskStyle == RedactionMaskStyle.None)
            {
                throw new ArgumentException(
                    "A policy needs a mask style of CategoryLabel, Placeholder or FixedMask.",
                    nameof(maskStyle));
            }
            if (double.IsNaN(minConfidence) || minConfidence < 0.0 || minConfidence > 1.0)
            {
                throw new ArgumentException("A minimum confidence is a number from 0 to 1.", nameof(minConfidence));
            }

            List<IPiiDetector> detectorCopy = new List<IPiiDetector>(detectors.Count);
            for (int i = 0; i < detectors.Count; i++)
            {
                IPiiDetector? detector = detectors[i];
                if (detector == null)
                {
                    throw new ArgumentException("A detector entry is null.", nameof(detectors));
                }

                detectorCopy.Add(detector);
            }

            Dictionary<RedactionCategory, RedactionMaskStyle> styleCopy =
                new Dictionary<RedactionCategory, RedactionMaskStyle>();
            if (categoryStyles != null)
            {
                foreach (KeyValuePair<RedactionCategory, RedactionMaskStyle> entry in categoryStyles)
                {
                    if (entry.Key == RedactionCategory.None)
                    {
                        throw new ArgumentException(
                            "A category style needs a category other than None.",
                            nameof(categoryStyles));
                    }
                    if (entry.Value == RedactionMaskStyle.None)
                    {
                        throw new ArgumentException(
                            "A category style is CategoryLabel, Placeholder or FixedMask, never None.",
                            nameof(categoryStyles));
                    }

                    styleCopy.Add(entry.Key, entry.Value);
                }
            }

            _detectors = detectorCopy;
            _categoryStyles = styleCopy;
            this.maskStyle = maskStyle;
            this.minConfidence = minConfidence;
        }

        /// <summary>The detectors to run, in order.</summary>
        public IReadOnlyList<IPiiDetector> Detectors { get { return _detectors.AsReadOnly(); } }

        /// <summary>The style of every category that has no entry of its own.</summary>
        public RedactionMaskStyle maskStyle { get; }

        /// <summary>The least confidence a detection needs to be masked, from 0 to 1.</summary>
        public double minConfidence { get; }

        /// <summary>The categories whose style differs from <see cref="maskStyle"/>.</summary>
        public IReadOnlyDictionary<RedactionCategory, RedactionMaskStyle> CategoryStyles
        {
            get { return new ReadOnlyDictionary<RedactionCategory, RedactionMaskStyle>(_categoryStyles); }
        }

        /// <summary>The style one category gets: its own entry, or the default.</summary>
        /// <param name="category">The category of a detection.</param>
        /// <returns>The style to use.</returns>
        internal RedactionMaskStyle StyleFor(RedactionCategory category)
        {
            RedactionMaskStyle style;
            if (_categoryStyles.TryGetValue(category, out style))
            {
                return style;
            }

            return maskStyle;
        }
    }
}

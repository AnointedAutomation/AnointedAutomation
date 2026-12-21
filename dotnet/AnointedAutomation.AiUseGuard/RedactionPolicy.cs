// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one <see cref="Redaction.RedactionEngine"/> run uses: the detectors to run, the mask style every category gets, the
    /// minimum confidence a detection needs to be masked, and the categories whose style differs from the default.
    /// Every value is required or has a stated default, and an invalid policy is rejected when it is built, so a run
    /// never guesses.
    /// </summary>
    public sealed class RedactionPolicy
    {
        private readonly Dictionary<RedactionCategory, MaskingKind> _categoryStyles;
        private readonly List<IDetector> _detectors;

        /// <summary>Creates a policy that masks every detection and gives every category the same style.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; at least one entry.</param>
        /// <param name="maskStyle">The style of every category. <see cref="MaskingKind.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">
        /// The detectors are null or empty, an entry is null, or the style is <see cref="MaskingKind.Unknown"/>.
        /// </exception>
        public RedactionPolicy(IReadOnlyList<IDetector> detectors, MaskingKind maskStyle)
            : this(detectors, maskStyle, 0.0, null)
        {
        }

        /// <summary>Creates a policy with a minimum confidence and one style for every category.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; at least one entry.</param>
        /// <param name="maskStyle">The style of every category. <see cref="MaskingKind.Unknown"/> is rejected.</param>
        /// <param name="minConfidence">The least confidence a detection needs, from 0 to 1. 0 keeps every detection.</param>
        /// <exception cref="ArgumentException">
        /// The detectors are null or empty, an entry is null, the style is <see cref="MaskingKind.Unknown"/>, or the
        /// minimum confidence is not a number from 0 to 1.
        /// </exception>
        public RedactionPolicy(IReadOnlyList<IDetector> detectors, MaskingKind maskStyle, double minConfidence)
            : this(detectors, maskStyle, minConfidence, null)
        {
        }

        /// <summary>Creates a policy and gives some categories a style of their own.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null; at least one entry.</param>
        /// <param name="maskStyle">
        /// The style of every category that has no entry in <paramref name="categoryStyles"/>.
        /// <see cref="MaskingKind.Unknown"/> is rejected.
        /// </param>
        /// <param name="minConfidence">The least confidence a detection needs, from 0 to 1. 0 keeps every detection.</param>
        /// <param name="categoryStyles">
        /// The styles that differ from the default. Null means no exceptions; an entry may not be
        /// <see cref="RedactionCategory.None"/> and its style may not be <see cref="MaskingKind.Unknown"/>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The detectors are null or empty, an entry is null, two detectors share an id, the style is
        /// <see cref="MaskingKind.Unknown"/>, the minimum confidence is not a number from 0 to 1, or an exception names
        /// an undetermined category or kind.
        /// </exception>
        public RedactionPolicy(
            IReadOnlyList<IDetector> detectors,
            MaskingKind maskStyle,
            double minConfidence,
            IReadOnlyDictionary<RedactionCategory, MaskingKind>? categoryStyles)
        {
            if (detectors == null || detectors.Count == 0)
            {
                throw new ArgumentException("A redaction policy needs at least one detector.", nameof(detectors));
            }
            if (maskStyle == MaskingKind.Unknown)
            {
                throw new ArgumentException(
                    "A policy needs a mask style of Mask, Label or Placeholder.",
                    nameof(maskStyle));
            }
            if (double.IsNaN(minConfidence) || minConfidence < 0.0 || minConfidence > 1.0)
            {
                throw new ArgumentException("A minimum confidence is a number from 0 to 1.", nameof(minConfidence));
            }

            List<IDetector> detectorCopy = CopyDetectors(detectors);

            Dictionary<RedactionCategory, MaskingKind> styleCopy = CopyStyles(categoryStyles);

            _detectors = detectorCopy;
            _categoryStyles = styleCopy;
            this.maskStyle = maskStyle;
            this.minConfidence = minConfidence;
        }

        /// <summary>The categories whose style differs from <see cref="maskStyle"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyDictionary<RedactionCategory, MaskingKind> CategoryStyles
        {
            get { return new ReadOnlyDictionary<RedactionCategory, MaskingKind>(_categoryStyles); }
        }

        /// <summary>The detectors to run, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<IDetector> Detectors { get { return _detectors.AsReadOnly(); } }

        /// <summary>The style of every category that has no entry of its own.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public MaskingKind maskStyle { get; }

        /// <summary>The least confidence a detection needs to be masked, from 0 to 1.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public double minConfidence { get; }

        /// <summary>The style one category gets: its own entry, or the default.</summary>
        /// <param name="category">The category of a detection.</param>
        /// <returns>The style to use.</returns>
        internal MaskingKind StyleFor(RedactionCategory category)
        {
            MaskingKind style;
            if (_categoryStyles.TryGetValue(category, out style))
            {
                return style;
            }

            return maskStyle;
        }

        private static List<IDetector> CopyDetectors(IReadOnlyList<IDetector> detectors)
        {
            List<IDetector> detectorCopy = new List<IDetector>(detectors.Count);
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < detectors.Count; i++)
            {
                IDetector? detector = detectors[i];
                if (detector == null)
                {
                    throw new ArgumentException("A detector entry is null.", nameof(detectors));
                }
                if (!seenIds.Add(detector.Id))
                {
                    throw new ArgumentException(
                        "Two detectors share the id '" + detector.Id + "'; a policy needs one detector per id.",
                        nameof(detectors));
                }

                detectorCopy.Add(detector);
            }
            return detectorCopy;
        }

        private static Dictionary<RedactionCategory, MaskingKind> CopyStyles(IReadOnlyDictionary<RedactionCategory, MaskingKind>? categoryStyles)
        {
            Dictionary<RedactionCategory, MaskingKind> styleCopy =
                new Dictionary<RedactionCategory, MaskingKind>();
            if (categoryStyles != null)
            {
                foreach (KeyValuePair<RedactionCategory, MaskingKind> entry in categoryStyles)
                {
                    if (entry.Key == RedactionCategory.None)
                    {
                        throw new ArgumentException(
                            "A category style needs a category other than None.",
                            nameof(categoryStyles));
                    }
                    if (entry.Value == MaskingKind.Unknown)
                    {
                        throw new ArgumentException(
                            "A category kind is Mask, Label or Placeholder, never Unknown.",
                            nameof(categoryStyles));
                    }

                    styleCopy.Add(entry.Key, entry.Value);
                }
            }
            return styleCopy;
        }
    }
}

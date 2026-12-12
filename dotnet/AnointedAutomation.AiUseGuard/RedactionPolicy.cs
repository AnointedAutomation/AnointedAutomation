// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one guard run uses: the detectors to run, the least confidence a detection needs, the masking kind every
    /// category gets, and the categories whose kind differs from the default. Every value is required or validated
    /// here, so a run never guesses: a policy with no detector, two detectors of the same id, an undetermined masking
    /// kind or a strategy for a category no detector reports is rejected when it is built.
    /// </summary>
    public sealed class RedactionPolicy
    {
        private readonly List<IDetector> _detectors;
        private readonly Dictionary<string, MaskingKind> _categoryStrategies;

        /// <summary>Creates a policy.</summary>
        /// <param name="detectors">The detectors to run, in order. Not null and not empty.</param>
        /// <param name="minConfidence">The least confidence a detection needs, from 0 to 1.</param>
        /// <param name="defaultStrategy">The masking kind of every category that has no entry in <paramref name="categoryStrategies"/>. Not <see cref="MaskingKind.Unknown"/>.</param>
        /// <param name="categoryStrategies">
        /// The kinds that differ from the default, keyed by category. Not null; may be empty. Every key must be a
        /// category one of the detectors reports, and no value may be <see cref="MaskingKind.Unknown"/>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The detectors are null or empty, two detectors share an id, the minimum confidence is not a number from 0
        /// to 1, the default strategy is <see cref="MaskingKind.Unknown"/>, a strategy is <see cref="MaskingKind.Unknown"/>,
        /// or a strategy names a category no detector reports.
        /// </exception>
        public RedactionPolicy(
            IReadOnlyList<IDetector> detectors,
            double minConfidence,
            MaskingKind defaultStrategy,
            IReadOnlyDictionary<string, MaskingKind> categoryStrategies)
        {
            if (detectors == null || detectors.Count == 0)
            {
                throw new ArgumentException("A redaction policy needs at least one detector.", nameof(detectors));
            }

            List<IDetector> detectorCopy = new List<IDetector>(detectors.Count);
            Dictionary<string, IDetector> seenIds = new Dictionary<string, IDetector>(StringComparer.Ordinal);
            for (int i = 0; i < detectors.Count; i++)
            {
                IDetector? detector = detectors[i];
                if (detector == null)
                {
                    throw new ArgumentException("A detector entry is null.", nameof(detectors));
                }

                if (seenIds.ContainsKey(detector.Id))
                {
                    throw new ArgumentException(
                        "Two detectors share the id '" + detector.Id + "'. A policy needs one detector per id.",
                        nameof(detectors));
                }

                seenIds.Add(detector.Id, detector);
                detectorCopy.Add(detector);
            }

            if (double.IsNaN(minConfidence) || minConfidence < 0.0 || minConfidence > 1.0)
            {
                throw new ArgumentException("A minimum confidence is a number from 0 to 1.", nameof(minConfidence));
            }
            if (defaultStrategy == MaskingKind.Unknown)
            {
                throw new ArgumentException(
                    "A policy needs a default masking kind of Mask, Label or Placeholder, never Unknown.",
                    nameof(defaultStrategy));
            }
            if (categoryStrategies == null)
            {
                throw new ArgumentException(
                    "A policy needs its category strategies; use an empty one for none.",
                    nameof(categoryStrategies));
            }

            HashSet<string> knownCategories = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < detectorCopy.Count; i++)
            {
                IReadOnlyList<string> categories = detectorCopy[i].Categories;
                for (int j = 0; j < categories.Count; j++)
                {
                    knownCategories.Add(categories[j]);
                }
            }

            Dictionary<string, MaskingKind> strategyCopy = new Dictionary<string, MaskingKind>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, MaskingKind> entry in categoryStrategies)
            {
                if (entry.Value == MaskingKind.Unknown)
                {
                    throw new ArgumentException(
                        "A category strategy is Mask, Label or Placeholder, never Unknown.",
                        nameof(categoryStrategies));
                }
                if (!knownCategories.Contains(entry.Key))
                {
                    throw new ArgumentException(
                        "Unknown category '" + entry.Key + "': no detector in the policy reports it.",
                        nameof(categoryStrategies));
                }

                strategyCopy.Add(entry.Key, entry.Value);
            }

            _detectors = detectorCopy;
            _categoryStrategies = strategyCopy;
            this.MinConfidence = minConfidence;
            this.DefaultStrategy = defaultStrategy;
        }

        /// <summary>The detectors to run, in order.</summary>
        public IReadOnlyList<IDetector> Detectors
        {
            get { return _detectors.AsReadOnly(); }
        }

        /// <summary>The least confidence a detection needs to be masked, from 0 to 1.</summary>
        public double MinConfidence { get; }

        /// <summary>The masking kind of every category that has no entry in <see cref="CategoryStrategies"/>.</summary>
        public MaskingKind DefaultStrategy { get; }

        /// <summary>The categories whose masking kind differs from <see cref="DefaultStrategy"/>.</summary>
        public IReadOnlyDictionary<string, MaskingKind> CategoryStrategies
        {
            get { return new ReadOnlyDictionary<string, MaskingKind>(_categoryStrategies); }
        }

        /// <summary>The masking kind one category gets: its own entry, or <see cref="DefaultStrategy"/>.</summary>
        /// <param name="category">The category of a detection.</param>
        /// <returns>The kind to use.</returns>
        public MaskingKind StrategyFor(string category)
        {
            MaskingKind strategy;
            if (_categoryStrategies.TryGetValue(category, out strategy))
            {
                return strategy;
            }

            return DefaultStrategy;
        }
    }
}

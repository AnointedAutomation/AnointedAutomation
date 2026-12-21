// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The one overlap rule of the guard: of two detections that cover the same character, the longer span wins; an
    /// equal length goes to the higher confidence; an equal confidence goes to the stricter category; and if all three
    /// are equal, the ordinal-smaller detector id wins, so no result depends on the order the detectors ran in. A
    /// detection that loses every comparison is dropped from the kept list.
    /// </summary>
    /// <remarks>
    /// The categories, strictest first: <see cref="RedactionCategory.CounselingNote"/>,
    /// <see cref="RedactionCategory.PastoralNote"/>, <see cref="RedactionCategory.SocialSecurityNumber"/>,
    /// <see cref="RedactionCategory.PersonName"/>, <see cref="RedactionCategory.StreetAddress"/>,
    /// <see cref="RedactionCategory.Phone"/>, <see cref="RedactionCategory.Email"/> and
    /// <see cref="RedactionCategory.Custom"/>. A note about a person is stricter than an identifier, and a category the
    /// application defines is the least known.
    /// </remarks>
    internal static class OverlapResolver
    {
        private static readonly Dictionary<RedactionCategory, int> StrictnessRanks =
            new Dictionary<RedactionCategory, int>
            {
                { RedactionCategory.CounselingNote, 7 },
                { RedactionCategory.PastoralNote, 6 },
                { RedactionCategory.SocialSecurityNumber, 5 },
                { RedactionCategory.PersonName, 4 },
                { RedactionCategory.StreetAddress, 3 },
                { RedactionCategory.Phone, 2 },
                { RedactionCategory.Email, 1 },
                { RedactionCategory.Custom, 0 }
            };

        /// <summary>Keeps one detection of every overlap and drops the rest.</summary>
        /// <param name="detections">Every detection to consider. Not null; may be empty.</param>
        /// <returns>The kept detections, ordered by start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="detections"/> is null.</exception>
        /// <exception cref="ArgumentException">An entry is null.</exception>
        internal static IReadOnlyList<Detection> Resolve(IReadOnlyList<Detection> detections)
        {
            if (detections == null)
            {
                throw new ArgumentNullException(nameof(detections));
            }

            List<Detection> ordered = new List<Detection>(detections.Count);
            for (int i = 0; i < detections.Count; i++)
            {
                Detection detection = detections[i];
                if (detection == null)
                {
                    throw new ArgumentException("A detection entry is null.", nameof(detections));
                }

                ordered.Add(detection);
            }

            ordered.Sort(CompareByStrength);
            List<Detection> kept = new List<Detection>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                Detection candidate = ordered[i];
                if (OverlapsAny(candidate, kept))
                {
                    continue;
                }

                kept.Add(candidate);
            }

            kept.Sort(CompareByStart);
            return kept.AsReadOnly();
        }

        /// <summary>Orders the kept detections by start, then by the order they were kept.</summary>
        /// <param name="left">The first detection.</param>
        /// <param name="right">The second detection.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByStart(Detection left, Detection right)
        {
            return left.start.CompareTo(right.start);
        }

        /// <summary>Orders the stronger detection first: longer, then surer, then stricter, then the smaller id.</summary>
        /// <param name="left">The first detection.</param>
        /// <param name="right">The second detection.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByStrength(Detection left, Detection right)
        {
            if (left.length != right.length)
            {
                return right.length.CompareTo(left.length);
            }
            int confidenceOrder = right.confidence.CompareTo(left.confidence);
            if (confidenceOrder != 0)
            {
                return confidenceOrder;
            }
            int leftRank = Strictness(left.category);
            int rightRank = Strictness(right.category);
            if (leftRank != rightRank)
            {
                return rightRank.CompareTo(leftRank);
            }
            if (!string.Equals(left.DetectorId, right.DetectorId, StringComparison.Ordinal))
            {
                return string.CompareOrdinal(left.DetectorId, right.DetectorId);
            }

            return left.start.CompareTo(right.start);
        }

        /// <summary>Tells whether a detection shares a character with a kept one.</summary>
        /// <param name="candidate">The detection to test.</param>
        /// <param name="kept">The kept detections.</param>
        /// <returns>True when one kept detection overlaps the candidate.</returns>
        private static bool OverlapsAny(Detection candidate, List<Detection> kept)
        {
            int candidateEnd = candidate.start + candidate.length;
            for (int i = 0; i < kept.Count; i++)
            {
                Detection other = kept[i];
                int otherEnd = other.start + other.length;
                if (candidate.start < otherEnd && other.start < candidateEnd)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Ranks how strictly the package treats a category, higher being stricter.</summary>
        /// <param name="category">The category of a detection.</param>
        /// <returns>7 for a counseling note down to 0 for an application-defined category.</returns>
        /// <exception cref="ArgumentException"><paramref name="category"/> is <see cref="RedactionCategory.None"/>.</exception>
        private static int Strictness(RedactionCategory category)
        {
            int rank;
            if (!StrictnessRanks.TryGetValue(category, out rank))
            {
                throw new ArgumentException("A detection never carries the undetermined category.", nameof(category));
            }

            return rank;
        }
    }
}

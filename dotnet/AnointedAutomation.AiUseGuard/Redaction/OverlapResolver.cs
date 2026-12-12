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
        /// <summary>Keeps one detection of every overlap and drops the rest.</summary>
        /// <param name="detections">Every detection to consider. Not null; may be empty.</param>
        /// <returns>The kept detections, ordered by start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="detections"/> is null.</exception>
        /// <exception cref="ArgumentException">An entry is null.</exception>
        internal static IReadOnlyList<RedactionMatch> Resolve(IReadOnlyList<RedactionMatch> detections)
        {
            if (detections == null)
            {
                throw new ArgumentNullException(nameof(detections));
            }

            List<RedactionMatch> ordered = new List<RedactionMatch>(detections.Count);
            for (int i = 0; i < detections.Count; i++)
            {
                RedactionMatch detection = detections[i];
                if (detection == null)
                {
                    throw new ArgumentException("A detection entry is null.", nameof(detections));
                }

                ordered.Add(detection);
            }

            ordered.Sort(CompareByStrength);
            List<RedactionMatch> kept = new List<RedactionMatch>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                RedactionMatch candidate = ordered[i];
                if (OverlapsAny(candidate, kept))
                {
                    continue;
                }

                kept.Add(candidate);
            }

            kept.Sort(CompareByStart);
            return kept.AsReadOnly();
        }

        /// <summary>Tells whether a detection shares a character with a kept one.</summary>
        /// <param name="candidate">The detection to test.</param>
        /// <param name="kept">The kept detections.</param>
        /// <returns>True when one kept detection overlaps the candidate.</returns>
        private static bool OverlapsAny(RedactionMatch candidate, List<RedactionMatch> kept)
        {
            int candidateEnd = candidate.start + candidate.length;
            for (int i = 0; i < kept.Count; i++)
            {
                RedactionMatch other = kept[i];
                int otherEnd = other.start + other.length;
                if (candidate.start < otherEnd && other.start < candidateEnd)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Orders the stronger detection first: longer, then surer, then stricter, then the smaller id.</summary>
        /// <param name="left">The first detection.</param>
        /// <param name="right">The second detection.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByStrength(RedactionMatch left, RedactionMatch right)
        {
            if (left.length != right.length)
            {
                return right.length.CompareTo(left.length);
            }
            if (left.confidence != right.confidence)
            {
                return right.confidence.CompareTo(left.confidence);
            }
            if (Strictness(left.category) != Strictness(right.category))
            {
                return Strictness(right.category).CompareTo(Strictness(left.category));
            }
            if (!string.Equals(left.DetectorId, right.DetectorId, StringComparison.Ordinal))
            {
                return string.CompareOrdinal(left.DetectorId, right.DetectorId);
            }

            return left.start.CompareTo(right.start);
        }

        /// <summary>Orders the kept detections by start, then by the order they were kept.</summary>
        /// <param name="left">The first detection.</param>
        /// <param name="right">The second detection.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByStart(RedactionMatch left, RedactionMatch right)
        {
            return left.start.CompareTo(right.start);
        }

        /// <summary>Ranks how strictly the package treats a category, higher being stricter.</summary>
        /// <param name="category">The category of a detection.</param>
        /// <returns>7 for a counseling note down to 0 for an application-defined category.</returns>
        /// <exception cref="ArgumentException"><paramref name="category"/> is <see cref="RedactionCategory.None"/>.</exception>
        private static int Strictness(RedactionCategory category)
        {
            switch (category)
            {
                case RedactionCategory.CounselingNote:
                    return 7;
                case RedactionCategory.PastoralNote:
                    return 6;
                case RedactionCategory.SocialSecurityNumber:
                    return 5;
                case RedactionCategory.PersonName:
                    return 4;
                case RedactionCategory.StreetAddress:
                    return 3;
                case RedactionCategory.Phone:
                    return 2;
                case RedactionCategory.Email:
                    return 1;
                case RedactionCategory.Custom:
                    return 0;
                case RedactionCategory.None:
                default:
                    throw new ArgumentException("A detection never carries the undetermined category.", nameof(category));
            }
        }
    }
}

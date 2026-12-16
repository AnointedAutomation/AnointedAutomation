// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// One reusable answer in the bank: a stable id, a title, topic tags and every version of the text. The versions
    /// are ordered and numbered from 1 with no gaps, so the history cannot be rewritten silently.
    /// </summary>
    public sealed class Answer
    {
        /// <summary>Creates an answer.</summary>
        /// <param name="Id">The stable id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Title">The short title. Not blank.</param>
        /// <param name="Tags">Topic tags; each is trimmed, stored lower-case and de-duplicated, then sorted.</param>
        /// <param name="Versions">Every version, numbered 1, 2, 3 and so on with no gaps.</param>
        /// <param name="latestVersion">The number of the current version, which must exist in <paramref name="Versions"/>.</param>
        /// <param name="retired">True when the answer is no longer used.</param>
        /// <exception cref="ArgumentException">Any rule above is broken.</exception>
        public Answer(
            string Id,
            string Title,
            IReadOnlyList<string> Tags,
            IReadOnlyList<AnswerVersion> Versions,
            int latestVersion,
            bool retired)
        {
            if (Id == null)
            {
                throw new ArgumentNullException(nameof(Id));
            }
            if (!IdRules.IsValid(Id))
            {
                throw new ArgumentException(
                    "Answer id '" + Id + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (string.IsNullOrWhiteSpace(Title))
            {
                throw new ArgumentException("An answer needs a title.", nameof(Title));
            }
            if (Tags == null)
            {
                throw new ArgumentNullException(nameof(Tags));
            }
            if (Versions == null)
            {
                throw new ArgumentNullException(nameof(Versions));
            }
            if (Versions.Count == 0)
            {
                throw new ArgumentException("An answer needs at least one version.", nameof(Versions));
            }

            SortedSet<string> normalizedTags = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Tags.Count; i++)
            {
                string tag = Tags[i];
                if (string.IsNullOrWhiteSpace(tag))
                {
                    throw new ArgumentException("An answer tag must not be blank.", nameof(Tags));
                }
                normalizedTags.Add(tag.Trim().ToLowerInvariant());
            }

            List<AnswerVersion> orderedVersions = new List<AnswerVersion>(Versions.Count);
            for (int i = 0; i < Versions.Count; i++)
            {
                AnswerVersion item = Versions[i];
                if (item == null)
                {
                    throw new ArgumentException("An answer version must not be null.", nameof(Versions));
                }
                int expected = i + 1;
                if (item.version != expected)
                {
                    throw new ArgumentException(
                        "Answer versions must start at 1 and have no gaps; expected version " + expected
                        + " but found " + item.version + ".",
                        nameof(Versions));
                }
                orderedVersions.Add(item);
            }
            if (latestVersion < 1 || latestVersion > orderedVersions.Count)
            {
                throw new ArgumentException(
                    "Latest version " + latestVersion + " is not one of the " + orderedVersions.Count + " versions.",
                    nameof(latestVersion));
            }

            this.Id = Id;
            this.Title = Title;
            this.Tags = new List<string>(normalizedTags).AsReadOnly();
            this.Versions = orderedVersions.AsReadOnly();
            this.latestVersion = latestVersion;
            this.retired = retired;
            Latest = orderedVersions[latestVersion - 1];
        }

        /// <summary>The stable id.</summary>
        public string Id { get; }

        /// <summary>The short title.</summary>
        public string Title { get; }

        /// <summary>The topic tags, lower-case, distinct and sorted in ordinal order.</summary>
        public IReadOnlyList<string> Tags { get; }

        /// <summary>Every version, in version order.</summary>
        public IReadOnlyList<AnswerVersion> Versions { get; }

        /// <summary>The number of the current version.</summary>
        public int latestVersion { get; }

        /// <summary>True when the answer is no longer used.</summary>
        public bool retired { get; }

        /// <summary>The current version.</summary>
        public AnswerVersion Latest { get; }

        /// <summary>Creates a copy of this answer with a different latest version, retired flag or tags.</summary>
        /// <param name="latestVersion">The latest version of the copy.</param>
        /// <param name="retired">The retired flag of the copy.</param>
        /// <param name="tags">The tags of the copy.</param>
        /// <returns>The copy; this answer is not changed.</returns>
        internal Answer CopyWith(int latestVersion, bool retired, IReadOnlyList<string> tags)
        {
            return new Answer(Id, Title, tags, Versions, latestVersion, retired);
        }
    }
}

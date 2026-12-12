// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// One grant question's answer: an id, a title, the topic tags it answers and its numbered versions. The type is
    /// immutable, so <see cref="AnswerBank"/> replaces an answer with a new one instead of changing it in place, and
    /// every older version stays retrievable.
    /// </summary>
    public sealed class Answer
    {
        private readonly List<AnswerVersion> _versions;

        /// <summary>Creates an answer.</summary>
        /// <param name="id">The caller's id for the question, for example <c>mission</c>. Not blank.</param>
        /// <param name="title">The question's title. Not blank.</param>
        /// <param name="tags">The topic tags. Each is trimmed and lower-cased, and a repeated tag is kept once.</param>
        /// <param name="latestVersion">The version number that is the current wording.</param>
        /// <param name="retired">True when the answer left the tag search but stayed in history.</param>
        /// <param name="versions">The versions, numbered 1 up with no gap. At least one.</param>
        /// <exception cref="ArgumentException">An id, a title or a tag is blank, or the versions are not numbered 1 up.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The latest version is not one of the versions.</exception>
        public Answer(
            string id,
            string title,
            IReadOnlyList<string> tags,
            int latestVersion,
            bool retired,
            IReadOnlyList<AnswerVersion> versions)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer needs an id.", nameof(id));
            }
            if (!IdRules.IsValid(id))
            {
                throw new ArgumentException(
                    "Answer id '" + id + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("An answer needs a title.", nameof(title));
            }
            if (versions == null)
            {
                throw new ArgumentNullException(nameof(versions));
            }
            if (versions.Count == 0)
            {
                throw new ArgumentException("An answer needs at least one version.", nameof(versions));
            }
            for (int i = 0; i < versions.Count; i++)
            {
                if (versions[i] == null)
                {
                    throw new ArgumentException("A version list holds no null.", nameof(versions));
                }
                if (versions[i].version != i + 1)
                {
                    throw new ArgumentException(
                        "The versions of an answer are numbered 1 up with no gap; position "
                        + (i + 1).ToString(CultureInfo.InvariantCulture)
                        + " holds version "
                        + versions[i].version.ToString(CultureInfo.InvariantCulture)
                        + ".",
                        nameof(versions));
                }
            }
            if (latestVersion < 1 || latestVersion > versions.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(latestVersion),
                    "The latest version must be one of the versions, 1 to "
                    + versions.Count.ToString(CultureInfo.InvariantCulture)
                    + ", not "
                    + latestVersion.ToString(CultureInfo.InvariantCulture)
                    + ".");
            }
            Id = id;
            Title = title;
            Tags = BankRules.NormalizeTags(tags);
            this.latestVersion = latestVersion;
            this.retired = retired;
            _versions = new List<AnswerVersion>(versions);
        }

        /// <summary>Creates an answer, with the version list before the latest number and the retired flag.</summary>
        /// <param name="Id">The answer id.</param>
        /// <param name="Title">The question's title.</param>
        /// <param name="Tags">The topic tags.</param>
        /// <param name="Versions">The versions, numbered 1 up with no gap.</param>
        /// <param name="latestVersion">The version number that is the current wording.</param>
        /// <param name="retired">True when the answer left the tag search but stayed in history.</param>
        /// <exception cref="ArgumentException">An id, a title or a tag is blank, or the versions are not numbered 1 up.</exception>
        public Answer(
            string Id,
            string Title,
            IReadOnlyList<string> Tags,
            IReadOnlyList<AnswerVersion> Versions,
            int latestVersion,
            bool retired)
            : this(Id, Title, Tags, latestVersion, retired, Versions)
        {
        }

        /// <summary>The caller's id for the question, for example <c>mission</c>.</summary>
        public string Id { get; }

        /// <summary>The question's title.</summary>
        public string Title { get; }

        /// <summary>The topic tags, lower-case and with no duplicate, in the order they were given.</summary>
        public IReadOnlyList<string> Tags { get; }

        /// <summary>The version number that is the current wording.</summary>
        public int latestVersion { get; }

        /// <summary>True when the answer has been retired.</summary>
        public bool retired { get; }

        /// <summary>Every version, numbered 1 up, including the ones a rollback left behind.</summary>
        public IReadOnlyList<AnswerVersion> Versions { get { return _versions.AsReadOnly(); } }

        /// <summary>Creates a copy of this answer with a different latest version, retired flag or tags.</summary>
        /// <param name="latestVersion">The latest version of the copy.</param>
        /// <param name="retired">The retired flag of the copy.</param>
        /// <param name="tags">The tags of the copy.</param>
        /// <returns>The copy; this answer is not changed.</returns>
        internal Answer CopyWith(int latestVersion, bool retired, IReadOnlyList<string> tags)
        {
            return new Answer(Id, Title, tags, latestVersion, retired, _versions);
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// The answer bank over a store and a clock. This skeleton writes the bank as JSON; the editing operations arrive
    /// with #873.
    /// </summary>
    public sealed class AnswerBank
    {
        /// <summary>Creates a bank over a store and a clock.</summary>
        /// <param name="Store">Where the answers live. Not null.</param>
        /// <param name="Clock">The one time source. Not null.</param>
        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        public AnswerBank(IAnswerBankStore Store, IGrantClock Clock)
        {
            if (Store == null)
            {
                throw new ArgumentNullException(nameof(Store));
            }
            if (Clock == null)
            {
                throw new ArgumentNullException(nameof(Clock));
            }
            this.Store = Store;
            this.Clock = Clock;
        }

        /// <summary>Where the answers live.</summary>
        public IAnswerBankStore Store { get; }

        /// <summary>The one time source.</summary>
        public IGrantClock Clock { get; }

        /// <summary>
        /// Trims one answer's current version to a funder limit, keeping whole sentences and then whole clauses.
        /// </summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <param name="options">The limit and the word counting mode. Not null.</param>
        /// <returns>The trimmed text, the removed parts, the counts and, when the text cannot be cut, one finding.</returns>
        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        /// <exception cref="ArgumentException">The id is blank or the bank has no answer with that id.</exception>
        public TrimResult Latest(string id, TrimOptions options)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            Answer? answer = Store.Find(id);
            if (answer == null)
            {
                throw new ArgumentException("The bank has no answer with id '" + id + "'.", nameof(id));
            }
            return AnswerTrimmer.Trim(answer.Latest.Text, options);
        }

        /// <summary>
        /// Finds every answer that carries the tags, retired answers included, ordered by id in ordinal order so the
        /// same bank always answers a lookup the same way.
        /// </summary>
        /// <param name="tags">The tags to look for, at least one. Each is matched case-insensitively.</param>
        /// <param name="match">Whether one tag or every tag must be present. <see cref="TagMatch.None"/> is rejected.</param>
        /// <returns>The matching answers, in id order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tags"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The list is empty, a tag is blank, or <paramref name="match"/> is None.
        /// </exception>
        public IReadOnlyList<Answer> FindByTags(IEnumerable<string> tags, TagMatch match)
        {
            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }
            if (match == TagMatch.None || (match != TagMatch.Any && match != TagMatch.All))
            {
                throw new ArgumentException(
                    "A tag lookup needs a match of Any or All, not " + match + ".", nameof(match));
            }

            List<string> wanted = new List<string>();
            foreach (string tag in tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    throw new ArgumentException("A tag to look for must not be blank.", nameof(tags));
                }
                wanted.Add(tag.Trim().ToLowerInvariant());
            }
            if (wanted.Count == 0)
            {
                throw new ArgumentException("A tag lookup needs at least one tag.", nameof(tags));
            }

            List<Answer> matches = new List<Answer>();
            IReadOnlyList<Answer> answers = Store.All();
            for (int i = 0; i < answers.Count; i++)
            {
                if (Carries(answers[i], wanted, match))
                {
                    matches.Add(answers[i]);
                }
            }

            matches.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return matches.AsReadOnly();
        }

        /// <summary>
        /// Writes the whole bank as JSON in a fixed order: <c>schemaVersion</c> then every answer in id order. The same
        /// input gives the same bytes on every run.
        /// </summary>
        /// <returns>The JSON text, with LF line endings.</returns>
        public string ToJson()
        {
            IReadOnlyList<Answer> answers = Store.All();
            JsonWriterOptions options = new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                NewLine = "\n",
            };
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("schemaVersion", 1);
                    writer.WriteStartArray("answers");
                    for (int i = 0; i < answers.Count; i++)
                    {
                        WriteAnswer(writer, answers[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static bool Carries(Answer answer, IReadOnlyList<string> wanted, TagMatch match)
        {
            int found = 0;
            for (int i = 0; i < wanted.Count; i++)
            {
                if (HasTag(answer, wanted[i]))
                {
                    found++;
                }
            }

            if (match == TagMatch.All)
            {
                return found == wanted.Count;
            }

            return found > 0;
        }

        private static bool HasTag(Answer answer, string tag)
        {
            for (int i = 0; i < answer.Tags.Count; i++)
            {
                if (string.Equals(answer.Tags[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void WriteAnswer(Utf8JsonWriter writer, Answer answer)
        {
            writer.WriteStartObject();
            writer.WriteString("id", answer.Id);
            writer.WriteString("title", answer.Title);
            writer.WriteStartArray("tags");
            for (int i = 0; i < answer.Tags.Count; i++)
            {
                writer.WriteStringValue(answer.Tags[i]);
            }
            writer.WriteEndArray();
            writer.WriteStartArray("versions");
            for (int i = 0; i < answer.Versions.Count; i++)
            {
                WriteVersion(writer, answer.Versions[i]);
            }
            writer.WriteEndArray();
            writer.WriteNumber("latestVersion", answer.latestVersion);
            writer.WriteBoolean("retired", answer.retired);
            writer.WriteEndObject();
        }

        private static void WriteVersion(Utf8JsonWriter writer, AnswerVersion version)
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", version.version);
            writer.WriteString("text", version.Text);
            writer.WriteString("authorLabel", version.AuthorLabel);
            writer.WriteString("createdAt", version.createdAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
            if (version.UsedForNote == null)
            {
                writer.WriteNull("usedForNote");
            }
            else
            {
                writer.WriteString("usedForNote", version.UsedForNote);
            }
            writer.WriteEndObject();
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnointedAutomation.Logging;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Checks an answer against what was asked: every member once, every needed tag with text, and nothing else.
    /// </summary>
    public sealed class DocReplyParser
    {
        /// <summary>Refuses null values and unknown properties.</summary>
        private readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            RespectNullableAnnotations = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        /// <summary>
        /// Parses one answer.
        /// </summary>
        /// <param name="json">The answer.</param>
        /// <param name="requested">The members asked about, each DocId once.</param>
        /// <returns>The proposals, or why the answer was refused.</returns>
        public DocReplyResult Parse(string json, IReadOnlyList<DocWorkItem> requested)
        {
            ArgumentNullException.ThrowIfNull(json);
            ArgumentNullException.ThrowIfNull(requested);
            Reply? reply;
            try
            {
                reply = JsonSerializer.Deserialize<Reply>(json, options);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("anointed-docfill: an answer is not the expected JSON.", ex);
                return DocReplyResult.Refused("the answer is not the expected JSON.");
            }

            if (reply == null)
            {
                return DocReplyResult.Refused("the answer is null.");
            }

            Dictionary<string, DocWorkItem> wanted = requested.ToDictionary(item => item.DocId, StringComparer.Ordinal);
            List<DocProposal> proposals = new List<DocProposal>();
            foreach (ReplyMember? member in reply.Members)
            {
                DocWorkItem? item;
                if (member == null || !wanted.Remove(member.DocId, out item))
                {
                    return DocReplyResult.Refused("the answer has an unknown or repeated DocId.");
                }

                Dictionary<string, string>? tags = ReadTags(member, item);
                if (tags == null)
                {
                    return DocReplyResult.Refused("the tags of " + item.DocId + " are not exactly the needed ones with text.");
                }

                proposals.Add(new DocProposal(item, tags));
            }

            return wanted.Count == 0
                ? DocReplyResult.Accepted(proposals)
                : DocReplyResult.Refused("the answer is missing " + string.Join(", ", wanted.Keys) + ".");
        }

        /// <summary>Reads the tags of one member.</summary>
        /// <param name="member">What was answered.</param>
        /// <param name="item">What was asked.</param>
        /// <returns>The texts by key, or null when they are not exactly the needed ones with text.</returns>
        private static Dictionary<string, string>? ReadTags(ReplyMember member, DocWorkItem item)
        {
            Dictionary<string, string> tags = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ReplyTag? tag in member.Tags)
            {
                bool usable = tag != null
                    && item.NeededTags.Contains(tag.Key)
                    && DocText.Lines(tag.Value).Count > 0
                    && tags.TryAdd(tag.Key, tag.Value);
                if (!usable)
                {
                    return null;
                }
            }

            return tags.Count == item.NeededTags.Count ? tags : null;
        }

        /// <summary>The whole answer.</summary>
        private sealed class Reply
        {
            /// <summary>Gets the answered members.</summary>
            [JsonPropertyName("members")]
            public required List<ReplyMember?> Members { get; init; }
        }

        /// <summary>One answered member.</summary>
        private sealed class ReplyMember
        {
            /// <summary>Gets the documentation comment id.</summary>
            [JsonPropertyName("docId")]
            public required string DocId { get; init; }

            /// <summary>Gets the answered tags.</summary>
            [JsonPropertyName("tags")]
            public required List<ReplyTag?> Tags { get; init; }
        }

        /// <summary>One answered tag.</summary>
        private sealed class ReplyTag
        {
            /// <summary>Gets the tag key.</summary>
            [JsonPropertyName("key")]
            public required string Key { get; init; }

            /// <summary>Gets the text.</summary>
            [JsonPropertyName("value")]
            public required string Value { get; init; }
        }
    }
}

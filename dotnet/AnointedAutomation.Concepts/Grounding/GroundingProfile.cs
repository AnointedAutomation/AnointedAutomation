// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// The versioned premise given to a model: the creed (<see cref="Creed"/>) and the <see cref="GroundingRules"/>.
    /// The same build always gives the same <see cref="ContentHash"/>. It adds no doctrine of its own.
    /// </summary>
    public sealed class GroundingProfile
    {
        /// <summary>
        /// The id of the profile this library ships.
        /// </summary>
        public const string ChristianCreedId = "christian-creed";

        private GroundingProfile(string id, string version, string creedJson, IReadOnlyList<string> rules)
        {
            Id = id;
            Version = version;
            CreedJson = creedJson;
            Rules = rules;
            ContentHash = Hash(creedJson, rules);
        }

        /// <summary>
        /// Gets the lowercase hex SHA-256 of <see cref="CreedJson"/>, a line break and the rules joined by line breaks (UTF-8).
        /// </summary>
        public string ContentHash { get; }

        /// <summary>
        /// Gets the creed as JSON (<see cref="Creed.ToJson"/>).
        /// </summary>
        public string CreedJson { get; }

        /// <summary>
        /// Gets the profile id.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Gets the grounding rules, in order.
        /// </summary>
        public IReadOnlyList<string> Rules { get; }

        /// <summary>
        /// Gets the library version that built the profile.
        /// </summary>
        public string Version { get; }

        /// <summary>
        /// Builds the profile of this library version.
        /// </summary>
        /// <returns>The profile.</returns>
        public static GroundingProfile Current()
        {
            return new GroundingProfile(ChristianCreedId, Creed.LibraryVersion(), Creed.ToJson(), GroundingRules.All);
        }

        /// <summary>
        /// The rules followed by the creed prompt without the moral concept and virtue tables, for callers that pay by
        /// prompt length.
        /// </summary>
        /// <returns>The Markdown prompt.</returns>
        public string ToCorePrompt()
        {
            return RulesPrompt() + Creed.ToPrompt(false);
        }

        /// <summary>
        /// The rules followed by the full creed prompt (<see cref="Creed.ToPrompt()"/>).
        /// </summary>
        /// <returns>The Markdown prompt.</returns>
        public string ToPrompt()
        {
            return RulesPrompt() + Creed.ToPrompt(true);
        }

        /// <summary>
        /// Puts the core prompt ahead of a composed prompt body and derives the id from the whole text.
        /// </summary>
        internal ComposedPrompt Prefix(string idPrefix, string body)
        {
            string text = ToCorePrompt() + "\n" + body;
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
            return new ComposedPrompt(idPrefix + Convert.ToHexStringLower(hash).Substring(0, 16), text);
        }

        private static string Hash(string creedJson, IReadOnlyList<string> rules)
        {
            string content = creedJson + "\n" + string.Join("\n", rules);
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        }

        private string RulesPrompt()
        {
            StringBuilder md = new StringBuilder();
            md.Append("# Grounding rules\n\n");
            md.Append("Profile ").Append(Id).Append(' ').Append(Version).Append(", hash ").Append(ContentHash).Append(".\n\n");
            for (int i = 0; i < Rules.Count; i++)
            {
                md.Append(i + 1).Append(". ").Append(Rules[i]).Append('\n');
            }

            return md.Append('\n').ToString();
        }
    }
}

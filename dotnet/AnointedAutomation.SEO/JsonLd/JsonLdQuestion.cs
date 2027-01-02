// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>One question and its answer in an <c>FAQPage</c>.</summary>
    public sealed class JsonLdQuestion
    {
        /// <summary>Creates a question.</summary>
        /// <param name="name">The question text. Not null or empty.</param>
        /// <param name="answerText">The answer text. Not null or empty.</param>
        /// <exception cref="ArgumentException">The question or the answer is null or empty.</exception>
        public JsonLdQuestion(string name, string answerText)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A question needs text.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(answerText))
            {
                throw new ArgumentException("A question needs an answer.", nameof(answerText));
            }
            Name = name;
            AnswerText = answerText;
        }

        /// <summary>The answer text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string AnswerText { get; }

        /// <summary>The question text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Writes the question, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "Question";
            target["name"] = Name;
            target["acceptedAnswer"] = new JsonObject
            {
                ["@type"] = "Answer",
                ["text"] = AnswerText
            };
        }
    }
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Audit
{

    /// <summary>One page and its score.</summary>
    public sealed class PageScore
    {
        /// <summary>Creates a page score.</summary>
        /// <param name="url">The page URL.</param>
        /// <param name="score">The page score.</param>
        public PageScore(string url, int score)
        {
            Url = url;
            Score = score;
        }

        /// <summary>The page score.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Score { get; }

        /// <summary>The page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}

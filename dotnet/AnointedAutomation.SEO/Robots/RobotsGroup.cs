// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Robots
{

    /// <summary>
    /// One robots.txt user-agent group: the agents it applies to and their Allow, Disallow and Crawl-delay rules.
    /// </summary>
    public sealed class RobotsGroup
    {
        private readonly List<string> _allows = new List<string>();
        private readonly List<string> _disallows = new List<string>();
        private readonly List<string> _userAgents = new List<string>();

        /// <summary>Creates a group.</summary>
        /// <param name="userAgents">The user agent tokens. At least one, none null or empty.</param>
        /// <exception cref="ArgumentException">No user agent is given, or one is null or whitespace.</exception>
        public RobotsGroup(params string[] userAgents)
        {
            if (userAgents == null || userAgents.Length == 0)
            {
                throw new ArgumentException("A group needs at least one user agent.", nameof(userAgents));
            }
            for (int i = 0; i < userAgents.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(userAgents[i]))
                {
                    throw new ArgumentException("A user agent cannot be empty.", nameof(userAgents));
                }
                _userAgents.Add(userAgents[i].Trim());
            }
        }

        /// <summary>The Allow paths, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Allows { get { return _allows; } }

        /// <summary>The Crawl-delay in seconds, when the group sets one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public double? crawlDelay { get; private set; }

        /// <summary>The Disallow paths, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> Disallows { get { return _disallows; } }

        /// <summary>The user agent tokens this group applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> UserAgents { get { return _userAgents; } }

        /// <summary>Adds an Allow rule.</summary>
        /// <param name="path">The path to allow, for example <c>/public</c>. Not null or empty.</param>
        /// <returns>This group, so calls chain.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null or whitespace.</exception>
        public RobotsGroup Allow(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("An Allow rule needs a path.", nameof(path));
            }
            _allows.Add(path.Trim());
            return this;
        }

        /// <summary>Adds a Disallow rule.</summary>
        /// <param name="path">The path to disallow, for example <c>/private</c>, or <c>/</c> for everything.</param>
        /// <returns>This group, so calls chain.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null or whitespace.</exception>
        public RobotsGroup Disallow(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A Disallow rule needs a path.", nameof(path));
            }
            _disallows.Add(path.Trim());
            return this;
        }

        /// <summary>Sets the Crawl-delay.</summary>
        /// <param name="seconds">Seconds between requests. Zero or more.</param>
        /// <returns>This group, so calls chain.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative or not a number.</exception>
        public RobotsGroup WithCrawlDelay(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), "A Crawl-delay is zero or more seconds.");
            }
            crawlDelay = seconds;
            return this;
        }
    }
}

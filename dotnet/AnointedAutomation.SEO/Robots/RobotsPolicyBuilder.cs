// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Robots
{

    /// <summary>
    /// Fluent robots.txt builder. The default policy is <see cref="SearchEnginesOnly"/> (owner decision on #698,
    /// 2026-12-09): allow only search engines and block every AI crawler, training and AI search alike, with AI agents
    /// pointed to an API or MCP server by <see cref="PointAgentsTo"/>. The other AI presets (block training bots, allow
    /// search and citation bots, note the user triggered fetchers) are opt-in only. The bot names come from
    /// <see cref="CrawlerBots"/>, the shared catalog, not a copy.
    /// </summary>
    public sealed class RobotsPolicyBuilder
    {
        private readonly RobotsPolicy _policy = new RobotsPolicy();
        private RobotsGroup? _current;

        /// <summary>Adds an Allow rule to the current group.</summary>
        /// <param name="path">The path to allow.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="InvalidOperationException">No group has been started.</exception>
        public RobotsPolicyBuilder Allow(string path)
        {
            Current().Allow(path);
            return this;
        }

        /// <summary>Allows every crawler (a <c>User-agent: *</c> group with <c>Allow: /</c>).</summary>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder AllowEverything()
        {
            return StartGroup("*").Allow("/");
        }

        /// <summary>
        /// Opt-in, not the default: allows the AI crawlers that answer queries and cite pages, one <c>Allow: /</c> group
        /// per <see cref="CrawlerBots.Search"/> entry (OAI-SearchBot, Claude-SearchBot, PerplexityBot). The default
        /// policy, <see cref="SearchEnginesOnly"/>, blocks them.
        /// </summary>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder AllowSearchAndCitationBots()
        {
            IReadOnlyList<CrawlerBot> searchBots = CrawlerBots.Search;
            for (int i = 0; i < searchBots.Count; i++)
            {
                StartGroup(searchBots[i].Name).Allow("/");
            }
            _policy.WithSearchSignal(ContentSignalValue.Yes);
            return this;
        }

        /// <summary>
        /// Opt-in: blocks training crawlers only, one <c>Disallow: /</c> group per <see cref="CrawlerBots.Training"/>
        /// entry (GPTBot, ClaudeBot, Google-Extended and the rest) and an <c>ai-train=no</c> Content Signal. The default
        /// policy, <see cref="SearchEnginesOnly"/>, blocks every AI crawler instead.
        /// </summary>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder BlockTrainingBots()
        {
            IReadOnlyList<CrawlerBot> training = CrawlerBots.Training;
            for (int i = 0; i < training.Count; i++)
            {
                StartGroup(training[i].Name).Disallow("/");
            }
            _policy.WithAiTrainSignal(ContentSignalValue.No);
            return this;
        }

        /// <summary>The policy built so far.</summary>
        /// <returns>The policy, ready to render with <see cref="RobotsPolicy.ToText"/>.</returns>
        public RobotsPolicy Build()
        {
            return _policy;
        }

        /// <summary>Adds a comment line.</summary>
        /// <param name="text">The comment text, without the leading <c>#</c>.</param>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder Comment(string text)
        {
            _policy.WithComment(text);
            return this;
        }

        /// <summary>Sets all three Content Signals.</summary>
        /// <param name="search">Search signal.</param>
        /// <param name="aiInput">AI input signal.</param>
        /// <param name="aiTrain">AI training signal.</param>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder ContentSignals(ContentSignalValue search, ContentSignalValue aiInput, ContentSignalValue aiTrain)
        {
            _policy.WithContentSignals(search, aiInput, aiTrain);
            return this;
        }

        /// <summary>Sets the Crawl-delay of the current group.</summary>
        /// <param name="seconds">Seconds between requests. Zero or more.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="InvalidOperationException">No group has been started.</exception>
        public RobotsPolicyBuilder CrawlDelay(double seconds)
        {
            Current().WithCrawlDelay(seconds);
            return this;
        }

        /// <summary>Adds a Disallow rule to the current group.</summary>
        /// <param name="path">The path to disallow, or <c>/</c> for everything.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="InvalidOperationException">No group has been started.</exception>
        public RobotsPolicyBuilder Disallow(string path)
        {
            Current().Disallow(path);
            return this;
        }

        /// <summary>
        /// Opt-in: notes the user triggered fetchers (ChatGPT-User and the rest) in a comment without a rule, for a policy
        /// that blocks only training. The default policy, <see cref="SearchEnginesOnly"/>, blocks them.
        /// </summary>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder NoteUserTriggeredFetchers()
        {
            IReadOnlyList<CrawlerBot> fetchers = CrawlerBots.UserFetchers;
            for (int i = 0; i < fetchers.Count; i++)
            {
                _policy.WithComment(fetchers[i].Name + " fetches only when a person asks for the page; it is not a training crawler.");
            }
            return this;
        }

        /// <summary>
        /// Adds a comment that points AI agents to an API or MCP server instead of crawling. A comment, not a directive:
        /// robots.txt has no standard field for it.
        /// </summary>
        /// <param name="url">The API or MCP endpoint agents should use. Not null or empty.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
        public RobotsPolicyBuilder PointAgentsTo(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("Pointing agents somewhere needs a URL.", nameof(url));
            }
            _policy.WithComment("AI agents: use " + url.Trim() + " instead of crawling this site.");
            return this;
        }

        /// <summary>
        /// The default policy: one <c>Allow: /</c> group naming every <see cref="CrawlerBots.SearchEngines"/> entry, one
        /// <c>Disallow: /</c> group naming every <see cref="CrawlerBots.Ai"/> entry (training, AI search and citation,
        /// user triggered fetchers alike), a <c>User-agent: *</c> group with <c>Disallow: /</c> so only search engines are
        /// allowed, and the Content Signals <c>search=yes, ai-input=no, ai-train=no</c>.
        /// </summary>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder SearchEnginesOnly()
        {
            StartGroup(Names(CrawlerBots.SearchEngines)).Allow("/");
            StartGroup(Names(CrawlerBots.Ai)).Disallow("/");
            StartGroup("*").Disallow("/");
            _policy.WithContentSignals(ContentSignalValue.Yes, ContentSignalValue.No, ContentSignalValue.No);
            return this;
        }

        /// <summary>Adds a Sitemap line.</summary>
        /// <param name="url">The sitemap URL.</param>
        /// <returns>This builder, so calls chain.</returns>
        public RobotsPolicyBuilder Sitemap(string url)
        {
            _policy.AddSitemap(url);
            return this;
        }

        /// <summary>Starts a group for the given user agents; later Allow, Disallow and Crawl-delay calls join it.</summary>
        /// <param name="userAgents">The user agent tokens. At least one.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">No user agent is given, or one is null or whitespace.</exception>
        public RobotsPolicyBuilder StartGroup(params string[] userAgents)
        {
            _current = _policy.AddGroup(userAgents);
            return this;
        }

        private RobotsGroup Current()
        {
            if (_current == null)
            {
                throw new InvalidOperationException("Start a group with StartGroup before adding rules.");
            }
            return _current;
        }

        private static string[] Names(IReadOnlyList<CrawlerBot> bots)
        {
            string[] names = new string[bots.Count];
            for (int i = 0; i < bots.Count; i++)
            {
                names[i] = bots[i].Name;
            }
            return names;
        }
    }
}

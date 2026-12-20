// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.SEO.Robots
{
    /// <summary>A Content Signal value: <see cref="None"/> means the signal is not stated.</summary>
    public enum ContentSignalValue
    {
        /// <summary>Not stated.</summary>
        None = 0,

        /// <summary>Yes (may be used this way).</summary>
        Yes = 1,

        /// <summary>No (may not be used this way).</summary>
        No = 2
    }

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

    /// <summary>
    /// A robots.txt policy: user-agent groups, Sitemap lines and Content Signals (search, ai-input, ai-train), rendered
    /// by <see cref="ToText"/> and checked by <see cref="Validate"/>.
    /// </summary>
    public sealed class RobotsPolicy
    {
        private readonly List<string> _comments = new List<string>();
        private readonly List<RobotsGroup> _groups = new List<RobotsGroup>();
        private readonly List<string> _sitemaps = new List<string>();

        /// <summary>Creates an empty policy.</summary>
        public RobotsPolicy()
        {
        }

        /// <summary>The Content Signal for AI input, or <see cref="ContentSignalValue.None"/> when unstated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ContentSignalValue aiInput { get; private set; }

        /// <summary>The Content Signal for AI training, or <see cref="ContentSignalValue.None"/> when unstated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public ContentSignalValue aiTrain { get; private set; }

        /// <summary>The comment lines, rendered as <c># ...</c> at the top of the file.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> Comments { get { return _comments; } }

        /// <summary>The user-agent groups, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<RobotsGroup> Groups { get { return _groups; } }

        /// <summary>The Content Signal for search, or <see cref="ContentSignalValue.None"/> when unstated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ContentSignalValue search { get; private set; }

        /// <summary>The Sitemap URLs, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Sitemaps { get { return _sitemaps; } }

        /// <summary>Adds a user-agent group.</summary>
        /// <param name="userAgents">The user agent tokens. At least one.</param>
        /// <returns>The new group, so rules can be added to it.</returns>
        /// <exception cref="ArgumentException">No user agent is given, or one is null or whitespace.</exception>
        public RobotsGroup AddGroup(params string[] userAgents)
        {
            RobotsGroup group = new RobotsGroup(userAgents);
            _groups.Add(group);
            return group;
        }

        /// <summary>Adds a Sitemap line.</summary>
        /// <param name="url">The sitemap URL. Not null or empty; <see cref="Validate"/> reports when it is not absolute.</param>
        /// <returns>This policy, so calls chain.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
        public RobotsPolicy AddSitemap(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A sitemap needs a URL.", nameof(url));
            }
            _sitemaps.Add(url.Trim());
            return this;
        }

        /// <summary>
        /// Renders robots.txt: comments, user-agent groups, Sitemap lines and, when any signal is stated, a
        /// Content Signals group.
        /// </summary>
        /// <returns>The file contents, ending with a newline when the policy is not empty.</returns>
        public override string ToString()
        {
            return ToText();
        }

        /// <summary>
        /// Renders robots.txt: comments, user-agent groups, Sitemap lines and, when any signal is stated, a
        /// Content Signals group.
        /// </summary>
        /// <returns>The file contents, ending with a newline when the policy is not empty.</returns>
        public string ToText()
        {
            StringBuilder builder = new StringBuilder(256);

            for (int i = 0; i < _comments.Count; i++)
            {
                builder.Append("# ").Append(_comments[i]).Append('\n');
            }

            for (int i = 0; i < _groups.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }
                RobotsGroup group = _groups[i];
                AppendRules(builder, group);
            }

            for (int i = 0; i < _sitemaps.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }
                builder.Append("Sitemap: ").Append(_sitemaps[i]).Append('\n');
            }

            string signals = ContentSignalLine();
            if (signals.Length > 0)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }
                builder.Append("User-agent: *\n").Append(signals);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Checks the policy: every group has an Allow or Disallow rule, a sitemap is absolute, and a policy with no
        /// groups or no sitemap is reported.
        /// </summary>
        /// <returns>The findings.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();

            if (_groups.Count == 0)
            {
                report.Add(new SeoFinding("robots.policy.empty", SeoSeverity.Warning, "The policy has no user-agent groups."));
            }
            if (_sitemaps.Count == 0)
            {
                report.Add(new SeoFinding("robots.sitemap.missing", SeoSeverity.Warning, "The policy declares no Sitemap line."));
            }
            else
            {
                for (int i = 0; i < _sitemaps.Count; i++)
                {
                    if (!IsAbsoluteUrl(_sitemaps[i]))
                    {
                        report.Add(new SeoFinding("robots.sitemap.relative", SeoSeverity.Error, "Sitemap \"" + _sitemaps[i] + "\" is not an absolute http(s) URL.", _sitemaps[i]));
                    }
                }
            }

            for (int i = 0; i < _groups.Count; i++)
            {
                RobotsGroup group = _groups[i];
                ValidateGroup(group, report);
            }

            if (search == ContentSignalValue.None && aiInput == ContentSignalValue.None && aiTrain == ContentSignalValue.None)
            {
                report.Add(new SeoFinding("robots.content-signal.missing", SeoSeverity.Info, "The policy states no Content Signals; agents fall back to their defaults."));
            }
            return report;
        }

        /// <summary>Sets the AI input Content Signal.</summary>
        /// <param name="value">The signal value.</param>
        /// <returns>This policy, so calls chain.</returns>
        public RobotsPolicy WithAiInputSignal(ContentSignalValue value)
        {
            aiInput = value;
            return this;
        }

        /// <summary>Sets the AI training Content Signal.</summary>
        /// <param name="value">The signal value.</param>
        /// <returns>This policy, so calls chain.</returns>
        public RobotsPolicy WithAiTrainSignal(ContentSignalValue value)
        {
            aiTrain = value;
            return this;
        }

        /// <summary>Adds a comment line, rendered as <c># ...</c> at the top of the file.</summary>
        /// <param name="text">The comment text, without the leading <c>#</c>. Not null or empty.</param>
        /// <returns>This policy, so calls chain.</returns>
        /// <exception cref="ArgumentException"><paramref name="text"/> is null or whitespace.</exception>
        public RobotsPolicy WithComment(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A comment needs text.", nameof(text));
            }
            _comments.Add(text.Trim());
            return this;
        }

        /// <summary>Sets all three Content Signals.</summary>
        /// <param name="search">Search signal.</param>
        /// <param name="aiInput">AI input signal.</param>
        /// <param name="aiTrain">AI training signal.</param>
        /// <returns>This policy, so calls chain.</returns>
        public RobotsPolicy WithContentSignals(ContentSignalValue search, ContentSignalValue aiInput, ContentSignalValue aiTrain)
        {
            this.search = search;
            this.aiInput = aiInput;
            this.aiTrain = aiTrain;
            return this;
        }

        /// <summary>Sets the search Content Signal.</summary>
        /// <param name="value">The signal value.</param>
        /// <returns>This policy, so calls chain.</returns>
        public RobotsPolicy WithSearchSignal(ContentSignalValue value)
        {
            search = value;
            return this;
        }

        private static void AppendRules(StringBuilder builder, RobotsGroup group)
        {
            for (int j = 0; j < group.UserAgents.Count; j++)
            {
                builder.Append("User-agent: ").Append(group.UserAgents[j]).Append('\n');
            }
            for (int j = 0; j < group.Disallows.Count; j++)
            {
                builder.Append("Disallow: ").Append(group.Disallows[j]).Append('\n');
            }
            for (int j = 0; j < group.Allows.Count; j++)
            {
                builder.Append("Allow: ").Append(group.Allows[j]).Append('\n');
            }
            if (group.crawlDelay.HasValue)
            {
                builder.Append("Crawl-delay: ").Append(group.crawlDelay.Value.ToString("0.###", CultureInfo.InvariantCulture)).Append('\n');
            }
        }

        private string ContentSignalLine()
        {
            List<string> parts = new List<string>(3);
            if (search != ContentSignalValue.None)
            {
                parts.Add("search=" + SignalValue(search));
            }
            if (aiInput != ContentSignalValue.None)
            {
                parts.Add("ai-input=" + SignalValue(aiInput));
            }
            if (aiTrain != ContentSignalValue.None)
            {
                parts.Add("ai-train=" + SignalValue(aiTrain));
            }
            if (parts.Count == 0)
            {
                return string.Empty;
            }
            return "Content-Signal: " + string.Join(", ", parts) + "\n";
        }

        private static bool IsAbsoluteUrl(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static string SignalValue(ContentSignalValue value)
        {
            return value == ContentSignalValue.Yes ? "yes" : "no";
        }

        private static void ValidateGroup(RobotsGroup group, SeoReport report)
        {
            if (group.UserAgents.Count == 0)
            {
                report.Add(new SeoFinding("robots.group.empty", SeoSeverity.Error, "A group has no user agent."));
                return;
            }
            if (group.Allows.Count == 0 && group.Disallows.Count == 0)
            {
                report.Add(new SeoFinding("robots.group.no-rules", SeoSeverity.Error, "The group for " + string.Join(", ", group.UserAgents) + " has no Allow or Disallow rule."));
            }
            if (group.crawlDelay.HasValue && group.crawlDelay.Value > 120)
            {
                report.Add(new SeoFinding("robots.crawl-delay.long", SeoSeverity.Warning, "Crawl-delay is " + group.crawlDelay.Value.ToString("0.###", CultureInfo.InvariantCulture) + " seconds; most crawlers ignore a delay over 120."));
            }
        }
    }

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

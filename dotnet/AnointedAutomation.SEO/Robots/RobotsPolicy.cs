// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Robots
{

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
}

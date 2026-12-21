// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Redirects
{
    /// <summary>
    /// One permanent redirect: a source path, a target and the status to answer with (<c>301</c> or <c>308</c>).
    /// A source ending in <c>/*</c> matches a prefix and may use <c>*</c> in the target to carry the remainder.
    /// </summary>
    public sealed class RedirectRule
    {
        /// <summary>Creates a rule.</summary>
        /// <param name="from">The source path, starting with <c>/</c>; <c>/*</c> matches a subtree.</param>
        /// <param name="to">The target path, absolute URL or relative path; <c>*</c> is replaced by the wildcard remainder.</param>
        /// <param name="statusCode">301 (moved permanently) or 308 (permanent redirect, method preserved).</param>
        /// <exception cref="ArgumentException">A value is empty, the source has no leading slash, source and target are equal, or the status is not 301 or 308.</exception>
        public RedirectRule(string from, string to, int statusCode = 301)
        {
            if (string.IsNullOrWhiteSpace(from) || from[0] != '/')
            {
                throw new ArgumentException("A source must be a path starting with '/'.", nameof(from));
            }
            if (string.IsNullOrWhiteSpace(to))
            {
                throw new ArgumentException("A target is required.", nameof(to));
            }
            if (HasUnsafeTargetStart(to))
            {
                throw new ArgumentException("A target must not start with a double slash or a backslash.", nameof(to));
            }
            if (statusCode != 301 && statusCode != 308)
            {
                throw new ArgumentException("Only 301 and 308 are permanent redirects.", nameof(statusCode));
            }
            if (string.Equals(from, to, StringComparison.Ordinal))
            {
                throw new ArgumentException("A redirect cannot point at itself.", nameof(to));
            }
            From = from;
            To = to;
            this.statusCode = statusCode;
        }

        /// <summary>The source path; a trailing <c>/*</c> makes it a subtree rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string From { get; }

        /// <summary>True when the source ends in <c>/*</c>.</summary>
        public bool IsWildcard
        {
            get { return From.EndsWith("/*", StringComparison.Ordinal); }
        }

        /// <summary>301 or 308.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int statusCode { get; }

        /// <summary>The target path, absolute URL or relative path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string To { get; }

        private static bool HasUnsafeTargetStart(string target)
        {
            if (target[0] == '\\')
            {
                return true;
            }
            if (target.Length < 2)
            {
                return false;
            }
            bool firstIsSlash = target[0] == '/' || target[0] == '\\';
            bool secondIsSlash = target[1] == '/' || target[1] == '\\';
            return firstIsSlash && secondIsSlash;
        }
    }

    /// <summary>
    /// The result of applying the table to one path.
    /// </summary>
    public sealed class RedirectResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="applies">True when a rule matched.</param>
        /// <param name="location">The final target, or null when nothing matched.</param>
        /// <param name="statusCode">The status of the first hop, or 0 when nothing matched.</param>
        /// <param name="chain">Every source path visited, in order.</param>
        /// <param name="loop">True when the chain revisits a path.</param>
        public RedirectResult(bool applies, string? location, int statusCode, IReadOnlyList<string> chain, bool loop)
        {
            this.applies = applies;
            Location = location;
            this.statusCode = statusCode;
            Chain = chain;
            this.loop = loop;
        }

        /// <summary>True when a rule matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool applies { get; }

        /// <summary>Every source path visited, in order (the collapsed chain).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> Chain { get; }

        /// <summary>The final target, or null when nothing matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Location { get; }

        /// <summary>True when the chain revisits a path, which the host must not serve.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool loop { get; }

        /// <summary>The status of the first hop, or 0 when nothing matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int statusCode { get; }
    }

    /// <summary>
    /// A redirect map: permanent redirects with exact or subtree matching, loop detection, chain collapsing and a
    /// maximum hop count. Hosts apply the result themselves; this type has no ASP.NET dependency.
    /// </summary>
    public sealed class RedirectTable
    {
        /// <summary>The most hops followed before the chain is reported as too long.</summary>
        public const int MaxHops = 10;
        private readonly Dictionary<string, RedirectRule> _exact;

        private readonly List<RedirectRule> _rules;

        /// <summary>Creates an empty table.</summary>
        public RedirectTable()
        {
            _rules = new List<RedirectRule>();
            _exact = new Dictionary<string, RedirectRule>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Number of rules.</summary>
        public int Count { get { return _rules.Count; } }

        /// <summary>Every rule, in insertion order.</summary>
        public IReadOnlyList<RedirectRule> Rules { get { return _rules; } }

        /// <summary>Adds a rule.</summary>
        /// <param name="from">The source path, starting with <c>/</c>; <c>/*</c> matches a subtree.</param>
        /// <param name="to">The target.</param>
        /// <param name="statusCode">301 or 308.</param>
        /// <returns>This table, so calls can be chained.</returns>
        /// <exception cref="ArgumentException">The rule is invalid or the source is already mapped.</exception>
        public RedirectTable Add(string from, string to, int statusCode = 301)
        {
            return Add(new RedirectRule(from, to, statusCode));
        }

        /// <summary>Adds a rule.</summary>
        /// <param name="rule">The rule to add.</param>
        /// <returns>This table, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rule"/> is null.</exception>
        /// <exception cref="ArgumentException">The source is already mapped.</exception>
        public RedirectTable Add(RedirectRule rule)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }
            string key = Key(rule.From.EndsWith("*", StringComparison.Ordinal) ? rule.From.Substring(0, rule.From.Length - 1) : rule.From);
            if (rule.IsWildcard)
            {
                for (int i = 0; i < _rules.Count; i++)
                {
                    if (_rules[i].IsWildcard && string.Equals(Key(_rules[i].From.Substring(0, _rules[i].From.Length - 1)), key, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException("A subtree is already mapped: " + rule.From, nameof(rule));
                    }
                }
            }
            else
            {
                if (_exact.ContainsKey(key))
                {
                    throw new ArgumentException("A path is already mapped: " + rule.From, nameof(rule));
                }
                _exact.Add(key, rule);
            }
            _rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Applies the table to a path, following chains and stopping at a loop or <see cref="MaxHops"/>.
        /// </summary>
        /// <param name="path">The requested path, with an optional query string.</param>
        /// <returns>The collapsed result; <see cref="RedirectResult.applies"/> is false when nothing matched.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null or whitespace.</exception>
        public RedirectResult Apply(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }

            List<string> chain = new List<string>();
            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string key = Key(path);
            visited.Add(key);
            string location = path;
            int statusCode = 0;
            bool loop = false;

            for (int hop = 0; hop < MaxHops; hop++)
            {
                RedirectRule? rule = Find(key);
                if (rule == null)
                {
                    break;
                }
                chain.Add(key);
                if (statusCode == 0)
                {
                    statusCode = rule.statusCode;
                }
                location = Expand(rule, key);
                key = Key(location);
                if (!visited.Add(key))
                {
                    chain.Add(key);
                    loop = true;
                    break;
                }
            }

            if (chain.Count == 0)
            {
                return new RedirectResult(false, null, 0, chain, false);
            }
            return new RedirectResult(true, location, statusCode, chain, loop);
        }

        /// <summary>
        /// Finds the rule that matches a path, exact rules first.
        /// </summary>
        /// <param name="path">The path (a query string and fragment are ignored for matching).</param>
        /// <returns>The rule, or null when nothing matches.</returns>
        public RedirectRule? Find(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }
            string key = Key(path);
            if (_exact.TryGetValue(key, out RedirectRule? exact))
            {
                return exact;
            }
            for (int i = 0; i < _rules.Count; i++)
            {
                RedirectRule rule = _rules[i];
                if (!rule.IsWildcard)
                {
                    continue;
                }
                string prefix = Key(rule.From.Substring(0, rule.From.Length - 1));
                if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return rule;
                }
            }
            return null;
        }

        /// <summary>
        /// Checks the whole table before it is served: a rule that loops (directly or through other rules) is an error,
        /// and a rule that needs more than one hop is a warning because every extra hop costs a round trip.
        /// </summary>
        /// <returns>The findings as a report.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            for (int i = 0; i < _rules.Count; i++)
            {
                RedirectRule rule = _rules[i];
                string source = rule.IsWildcard ? rule.From.Substring(0, rule.From.Length - 1) : rule.From;
                RedirectResult result = Apply(source.Length == 0 ? "/" : source);
                if (result.loop)
                {
                    report.Add(new SeoFinding(
                        "redirect.loop",
                        SeoSeverity.Error,
                        "The redirect from " + rule.From + " loops: " + string.Join(" -> ", result.Chain) + ".",
                        rule.From));
                }
                else if (result.Chain.Count > 1)
                {
                    report.Add(new SeoFinding(
                        "redirect.chain",
                        SeoSeverity.Warning,
                        "The redirect from " + rule.From + " needs " + result.Chain.Count + " hops: " + string.Join(" -> ", result.Chain) + ".",
                        rule.From));
                }
            }
            return report;
        }

        private static string Expand(RedirectRule rule, string key)
        {
            if (!rule.IsWildcard)
            {
                return rule.To;
            }
            string prefix = Key(rule.From.Substring(0, rule.From.Length - 1));
            string remainder = key.Length >= prefix.Length ? key.Substring(prefix.Length) : string.Empty;
            remainder = remainder.TrimStart('/', '\\');
            return rule.To.Replace("*", remainder, StringComparison.Ordinal);
        }

        private static string Key(string path)
        {
            string working = path.Trim();
            int hash = working.IndexOf('#');
            if (hash >= 0)
            {
                working = working.Substring(0, hash);
            }
            int question = working.IndexOf('?');
            if (question >= 0)
            {
                working = working.Substring(0, question);
            }
            if (working.Length > 1 && working.EndsWith("/", StringComparison.Ordinal))
            {
                working = working.TrimEnd('/');
            }
            return working.Length == 0 ? "/" : working;
        }
    }
}

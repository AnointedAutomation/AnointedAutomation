// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// The part of robots.txt a crawl obeys, read by RFC 9309: the group of the most specific user-agent product token
    /// that matches ours, or the <c>*</c> group when none is named; the longest matching path wins and an Allow wins a
    /// tie; <c>*</c> and <c>$</c> are the only wildcards. A group that allows nothing stops every page.
    /// </summary>
    internal sealed class RobotsRules
    {
        /// <summary>The product token the kit names itself with when the user agent does not say otherwise.</summary>
        internal const string DefaultAgentToken = "anointed-a11y-audit";

        /// <summary>The rules of a site that has no robots.txt, or whose file says nothing about us.</summary>
        private static readonly RobotsRules AllowEverything = new RobotsRules(new List<KeyValuePair<bool, string>>(), false);

        /// <summary>The rules of a site whose robots.txt could not be read, which RFC 9309 treats as a full disallow.</summary>
        private static readonly RobotsRules DisallowEverything = new RobotsRules(new List<KeyValuePair<bool, string>>(), true);

        private readonly List<KeyValuePair<bool, string>> _rules;

        private RobotsRules(List<KeyValuePair<bool, string>> rules, bool disallowAll)
        {
            _rules = rules;
            disallowAllPages = disallowAll;
        }

        /// <summary>True when every path is disallowed, whatever the file says.</summary>
        internal bool disallowAllPages { get; }

        /// <summary>The rules of a site that allows every path.</summary>
        /// <returns>The allow-all rules.</returns>
        internal static RobotsRules AllowAll()
        {
            return AllowEverything;
        }

        /// <summary>The rules of a site that allows no path.</summary>
        /// <returns>The disallow-all rules.</returns>
        internal static RobotsRules DisallowAll()
        {
            return DisallowEverything;
        }

        /// <summary>
        /// Parses robots.txt for one user agent. Lines that name a group start a group; a group that names a more
        /// specific product token than another wins, and only its rules are used.
        /// </summary>
        /// <param name="robotsTxt">The file text. Not null.</param>
        /// <param name="userAgentToken">The product token the crawler names itself with. Not null or blank.</param>
        /// <returns>The rules of the most specific matching group.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="robotsTxt"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="userAgentToken"/> is null or blank.</exception>
        internal static RobotsRules Parse(string robotsTxt, string userAgentToken)
        {
            if (robotsTxt == null)
            {
                throw new ArgumentNullException(nameof(robotsTxt));
            }
            if (string.IsNullOrWhiteSpace(userAgentToken))
            {
                throw new ArgumentException("Robots rules need the product token of the crawler.", nameof(userAgentToken));
            }

            string token = userAgentToken.Trim().ToLowerInvariant();
            List<RobotsGroup> groups = ReadGroups(robotsTxt);

            int bestSpecificity = 0;
            bool starFound = false;
            List<KeyValuePair<bool, string>> rules = new List<KeyValuePair<bool, string>>();
            for (int i = 0; i < groups.Count; i++)
            {
                RobotsGroup group = groups[i];
                int specificity = group.Specificity(token);
                if (specificity == 0)
                {
                    starFound = true;
                    continue;
                }
                if (specificity > bestSpecificity)
                {
                    bestSpecificity = specificity;
                    rules.Clear();
                }
                if (specificity == bestSpecificity)
                {
                    rules.AddRange(group.Rules);
                }
            }

            if (bestSpecificity == 0 && starFound)
            {
                for (int i = 0; i < groups.Count; i++)
                {
                    if (groups[i].Specificity(token) == 0)
                    {
                        rules.AddRange(groups[i].Rules);
                    }
                }
            }

            return new RobotsRules(rules, false);
        }

        /// <summary>Tells whether the crawl may read a path.</summary>
        /// <param name="pathAndQuery">The path and query, for example <c>/about?x=1</c>. Not null.</param>
        /// <returns>True when no rule, or a longer Allow rule, covers the path.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pathAndQuery"/> is null.</exception>
        internal bool IsAllowed(string pathAndQuery)
        {
            if (pathAndQuery == null)
            {
                throw new ArgumentNullException(nameof(pathAndQuery));
            }
            if (disallowAllPages)
            {
                return false;
            }

            int bestLength = -1;
            bool allowed = true;
            for (int i = 0; i < _rules.Count; i++)
            {
                KeyValuePair<bool, string> rule = _rules[i];
                int length = MatchLength(rule.Value, pathAndQuery);
                if (length < 0)
                {
                    continue;
                }
                if (length > bestLength)
                {
                    bestLength = length;
                    allowed = rule.Key;
                    continue;
                }
                if (length == bestLength && rule.Key)
                {
                    // An Allow wins a tie with a Disallow of the same length, per RFC 9309.
                    allowed = true;
                }
            }

            return allowed;
        }

        /// <summary>Reads the groups of a robots.txt file, in the order it names them.</summary>
        /// <param name="robotsTxt">The file text.</param>
        /// <returns>The groups.</returns>
        private static List<RobotsGroup> ReadGroups(string robotsTxt)
        {
            List<RobotsGroup> groups = new List<RobotsGroup>();
            string[] lines = robotsTxt.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            RobotsGroup? current = null;
            bool lastLineWasAgent = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int comment = line.IndexOf('#');
                if (comment >= 0)
                {
                    line = line.Substring(0, comment);
                }
                line = line.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                int colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();

                if (string.Equals(key, "user-agent", StringComparison.Ordinal))
                {
                    if (!lastLineWasAgent || current == null)
                    {
                        current = new RobotsGroup();
                        groups.Add(current);
                    }
                    current.Agents.Add(value.ToLowerInvariant());
                    lastLineWasAgent = true;
                    continue;
                }

                lastLineWasAgent = false;
                if (current == null)
                {
                    continue;
                }
                if (value.Length == 0)
                {
                    // "Disallow:" with no path allows everything and is not a rule.
                    continue;
                }
                if (string.Equals(key, "disallow", StringComparison.Ordinal))
                {
                    current.Rules.Add(new KeyValuePair<bool, string>(false, value));
                }
                else if (string.Equals(key, "allow", StringComparison.Ordinal))
                {
                    current.Rules.Add(new KeyValuePair<bool, string>(true, value));
                }
            }

            return groups;
        }

        /// <summary>
        /// Measures how specifically a path pattern matches a path, or -1 when it does not match. A longer match wins,
        /// so a more specific rule beats a broader one. <c>*</c> matches any run of characters and a trailing <c>$</c>
        /// anchors the end of the path.
        /// </summary>
        /// <param name="pattern">The rule path, as the file gives it.</param>
        /// <param name="path">The path and query of the URL.</param>
        /// <returns>The length of the pattern, or -1 when it does not match.</returns>
        private static int MatchLength(string pattern, string path)
        {
            bool anchored = pattern.EndsWith("$", StringComparison.Ordinal);
            string body = anchored ? pattern.Substring(0, pattern.Length - 1) : pattern;
            string[] parts = body.Split('*');
            int position = 0;

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    continue;
                }

                if (i == 0)
                {
                    if (!path.StartsWith(part, StringComparison.Ordinal))
                    {
                        return -1;
                    }
                    position = part.Length;
                    continue;
                }

                int found = path.IndexOf(part, position, StringComparison.Ordinal);
                if (found < 0)
                {
                    return -1;
                }
                position = found + part.Length;
            }

            if (anchored && position != path.Length)
            {
                return -1;
            }

            return body.Length;
        }

        /// <summary>One robots.txt group: the user agents it names and its Allow and Disallow rules.</summary>
        private sealed class RobotsGroup
        {
            /// <summary>The user agent values the group names, lower case.</summary>
            internal List<string> Agents { get; } = new List<string>();

            /// <summary>The rules of the group: true for Allow, false for Disallow.</summary>
            internal List<KeyValuePair<bool, string>> Rules { get; } = new List<KeyValuePair<bool, string>>();

            /// <summary>
            /// How specifically the group names our crawler: 0 for <c>*</c>, otherwise the length of the matching
            /// product token, so a group that names the whole token beats one that names a prefix.
            /// </summary>
            /// <param name="token">Our product token, lower case.</param>
            /// <returns>The specificity, or -1 when the group does not name us.</returns>
            internal int Specificity(string token)
            {
                int best = -1;
                for (int i = 0; i < Agents.Count; i++)
                {
                    string agent = Agents[i];
                    if (string.Equals(agent, "*", StringComparison.Ordinal))
                    {
                        if (best < 0)
                        {
                            best = 0;
                        }
                        continue;
                    }
                    if (agent.Length == 0)
                    {
                        continue;
                    }
                    if (string.Equals(agent, token, StringComparison.Ordinal)
                        || token.StartsWith(agent, StringComparison.Ordinal))
                    {
                        int length = agent.Length;
                        if (length > best)
                        {
                            best = length;
                        }
                    }
                }

                return best;
            }
        }
    }
}

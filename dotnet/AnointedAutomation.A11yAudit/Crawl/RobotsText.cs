// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Crawl
{

    /// <summary>
    /// The part of robots.txt the crawler obeys: the <c>Disallow</c> and <c>Allow</c> rules of the <c>*</c> group and
    /// of our own user agent group, with the longest match winning, so a site that lets a path back in is respected.
    /// </summary>
    internal sealed class RobotsText
    {
        /// <summary>The agent token the crawler names itself with.</summary>
        internal const string AgentName = "anointed-a11y-audit";

        /// <summary>The rules of a site that has no robots.txt, which allow everything.</summary>
        internal static readonly RobotsText AllowAll = new RobotsText(new List<KeyValuePair<bool, string>>());

        private readonly List<KeyValuePair<bool, string>> _rules;

        private RobotsText(List<KeyValuePair<bool, string>> rules)
        {
            _rules = rules;
        }

        /// <summary>Tells whether the crawler may read a path.</summary>
        /// <param name="pathAndQuery">The path and query of the URL, for example <c>/about?x=1</c>.</param>
        /// <returns>True when no rule, or a longer Allow rule, covers the path.</returns>
        internal bool IsAllowed(string pathAndQuery)
        {
            int bestLength = -1;
            bool allowed = true;
            for (int i = 0; i < _rules.Count; i++)
            {
                KeyValuePair<bool, string> rule = _rules[i];
                if (rule.Value.Length == 0)
                {
                    continue;
                }

                if (!pathAndQuery.StartsWith(rule.Value, StringComparison.Ordinal))
                {
                    continue;
                }

                if (rule.Value.Length > bestLength)
                {
                    bestLength = rule.Value.Length;
                    allowed = rule.Key;
                }
            }

            return allowed;
        }

        /// <summary>Parses robots.txt.</summary>
        /// <param name="text">The file's text.</param>
        /// <returns>The rules of the <c>*</c> and our own agent groups.</returns>
        internal static RobotsText Parse(string text)
        {
            List<KeyValuePair<bool, string>> rules = new List<KeyValuePair<bool, string>>();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool applies = false;
            bool lastLineWasAgent = false;

            for (int i = 0; i < lines.Length; i++)
            {
                (string Key, string Value)? directive = ReadDirective(lines[i]);
                if (!directive.HasValue)
                {
                    continue;
                }
                (string key, string value) = directive.Value;

                if (string.Equals(key, "user-agent", StringComparison.Ordinal))
                {
                    // Consecutive user-agent lines name one group, so the group applies when any of them is ours.
                    if (!lastLineWasAgent)
                    {
                        applies = false;
                    }

                    applies = applies
                        || string.Equals(value, "*", StringComparison.Ordinal)
                        || value.ToLowerInvariant().Contains(AgentName, StringComparison.Ordinal);
                    lastLineWasAgent = true;
                    continue;
                }

                lastLineWasAgent = false;

                if (applies && value.Length > 0)
                {
                    AddRule(rules, key, value);
                }
            }

            return new RobotsText(rules);
        }

        private static void AddRule(List<KeyValuePair<bool, string>> rules, string key, string value)
        {
            if (string.Equals(key, "disallow", StringComparison.Ordinal))
            {
                rules.Add(new KeyValuePair<bool, string>(false, value));
            }
            else if (string.Equals(key, "allow", StringComparison.Ordinal))
            {
                rules.Add(new KeyValuePair<bool, string>(true, value));
            }
        }

        private static (string Key, string Value)? ReadDirective(string line)
        {
            int comment = line.IndexOf('#');
            if (comment >= 0)
            {
                line = line.Substring(0, comment);
            }
            line = line.Trim();
            if (line.Length == 0)
            {
                return null;
            }

            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                return null;
            }

            string key = line.Substring(0, colon).Trim().ToLowerInvariant();
            string value = line.Substring(colon + 1).Trim();
            return (key, value);
        }
    }
}

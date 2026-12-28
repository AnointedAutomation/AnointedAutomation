// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Which honeypot rule group a path belongs to.</summary>
    public enum HoneypotCategory
    {
        /// <summary>Not a honeypot.</summary>
        None = 0,

        /// <summary>Secret files and VCS folders (.env*, .git, .aws, .svn, .vscode, .DS_Store). The only category the zip bomb is served for.</summary>
        Secrets = 1,

        /// <summary>WordPress paths.</summary>
        WordPress = 2,

        /// <summary>PHP tools and web shells.</summary>
        Php = 3,

        /// <summary>Reconnaissance endpoints (actuator, registry catalog, server-status and similar).</summary>
        Recon = 4,

        /// <summary>The caller's own extra Paths and FileNames.</summary>
        Custom = 5
    }

    /// <summary>
    /// Classifies a request path against the enabled honeypot categories, the extra paths and names, and the exclusions
    /// (which win). Built once from the options; thread-safe.
    /// </summary>
    public sealed class HoneypotMatcher
    {
        private static readonly string[] PhpNames = { "info.php", "phpinfo.php", "style.php", "zwso.php" };
        private static readonly string[] PhpPaths = { "/phpmyadmin", "/cgi-bin" };
        private static readonly string[] ReconPaths = { "/actuator", "/debug/default/view", "/v2/_catalog", "/ecp", "/server-status" };
        private static readonly string[] SecretsNames = { ".env*", ".git", ".aws", ".svn", ".vscode", ".DS_Store" };
        private static readonly string[] WordPressNames = { "wlwmanifest.xml" };
        private static readonly string[] WordPressPaths = { "/wp-admin", "/wp-login.php", "/xmlrpc.php", "/wp-content", "/wp-includes" };
        private readonly PathExemptions _exclude;

        private readonly List<Rule> _rules = new List<Rule>();

        /// <summary>
        /// Initializes a new instance of the <see cref="HoneypotMatcher"/> class.
        /// </summary>
        /// <param name="options">The honeypot options.</param>
        /// <exception cref="ArgumentException">Thrown when an extra path or an exclusion does not start with "/".</exception>
        public HoneypotMatcher(HoneypotPathOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (options.Secrets)
            {
                _rules.Add(new Rule(HoneypotCategory.Secrets, null, SecretsNames));
            }
            if (options.WordPress)
            {
                _rules.Add(new Rule(HoneypotCategory.WordPress, WordPressPaths, WordPressNames));
            }
            if (options.Php)
            {
                _rules.Add(new Rule(HoneypotCategory.Php, PhpPaths, PhpNames));
            }
            if (options.Recon)
            {
                _rules.Add(new Rule(HoneypotCategory.Recon, ReconPaths, null));
            }
            _rules.Add(new Rule(HoneypotCategory.Custom, options.Paths, options.FileNames));
            _exclude = new PathExemptions(options.Exclude);
        }

        /// <summary>
        /// Classifies a path.
        /// </summary>
        /// <param name="path">The request path.</param>
        /// <returns>The first matching category, or <see cref="HoneypotCategory.None"/> when nothing matches or the path is excluded.</returns>
        public HoneypotCategory Match(PathString path)
        {
            if (!path.HasValue || _exclude.IsExempt(path))
            {
                return HoneypotCategory.None;
            }
            string[] segments = path.Value.Split('/', StringSplitOptions.RemoveEmptyEntries);
            Rule? matched = _rules.Find(rule => rule.Matches(path, segments));
            return matched == null ? HoneypotCategory.None : matched.Category;
        }

        /// <summary>
        /// Validates honeypot options without keeping a matcher.
        /// </summary>
        /// <param name="options">The honeypot options.</param>
        /// <exception cref="ArgumentException">Thrown when an extra path or an exclusion does not start with "/".</exception>
        public static void Validate(HoneypotPathOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            _ = PathExemptions.Parse(options.Exclude);
            _ = PathExemptions.Parse(options.Paths);
        }

        private sealed class Rule
        {
            private readonly List<string> _namePrefixes = new List<string>();
            private readonly HashSet<string> _names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private readonly PathExemptions _paths;

            public Rule(HoneypotCategory category, IEnumerable<string>? paths, IEnumerable<string>? names)
            {
                Category = category;
                _paths = new PathExemptions(paths);
                if (names != null)
                {
                    foreach (string name in names)
                    {
                        if (name.EndsWith("*", StringComparison.Ordinal))
                        {
                            _namePrefixes.Add(name.Substring(0, name.Length - 1));
                        }
                        else
                        {
                            _names.Add(name);
                        }
                    }
                }
            }

            public HoneypotCategory Category { get; }

            public bool Matches(PathString path, string[] segments)
            {
                if (_paths.IsExempt(path))
                {
                    return true;
                }
                foreach (string segment in segments)
                {
                    if (_names.Contains(segment))
                    {
                        return true;
                    }
                    if (_namePrefixes.Exists(prefix => segment.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    {
                        return true;
                    }
                }
                return false;
            }
        }
    }
}

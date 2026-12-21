// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.SEO.Audit;

namespace AnointedAutomation.SEO.Cli
{
    /// <summary>The parsed command line.</summary>
    internal sealed class SeoCliOptions
    {
        internal bool AllowPrivateHosts { get; set; }

        internal bool CheckLinks { get; set; } = true;

        internal bool CheckMarkdown { get; set; } = true;

        internal int Concurrency { get; set; } = 4;

        internal int? FailUnder { get; set; }

        internal bool Help { get; set; }

        internal bool Json { get; set; }

        internal int MaxPages { get; set; } = 25;

        internal int MaxUrls { get; set; } = 50;

        internal bool Pages { get; set; }

        internal List<string> PageUrls { get; } = new List<string>();

        internal bool Quiet { get; set; }

        internal string? Target { get; set; }

        internal TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

        internal string? UrlFile { get; set; }

        internal bool Version { get; set; }
    }

    /// <summary>
    /// The <c>anointed-seo</c> tool: audits a local repository with <see cref="RepositoryAudit"/> (no network) or one URL
    /// with <see cref="SeoAudit"/>, and prints the scored report as readable text or JSON. Kept out of <see cref="Program"/>
    /// so tests can drive it with a stub handler and captured writers.
    /// </summary>
    internal static class SeoCli
    {
        internal const int Failed = 1;
        internal const int Passed = 0;

        internal const string Usage =
            """
            anointed-seo audits a local repository's own code, or one URL for agent and search readiness.

            Usage:
              anointed-seo <directory> [options]
              anointed-seo <url> [options]

            A directory is scanned offline: page and API routes are mapped from Next.js, SvelteKit,
            Astro, Nuxt, Remix, React Router/TanStack, Vite and static HTML conventions, and the repository's robots.txt, sitemap.xml,
            llms files, product feeds and static HTML are checked. No network request is made.

            Options:
              --json               Print the machine readable report instead of readable text.
              --fail-under <n>     Exit 1 when the score is below n (0-100).
              --timeout <seconds>  Timeout for each request. URL audits only. Default 30.
              --max-urls <n>       Check at most n sitemap URLs for status, redirects and loops. 0 skips
                                   the check. URL audits only. Default 50.
              --pages              Audit the pages listed in the site's sitemap. URL audits only.
              --page-url <url>     Audit this page (repeatable); switches to an explicit list.
                                   URL audits only.
              --url-file <path>    Audit the URLs in a file, one per line; # comments and blank
                                   lines are ignored. URL audits only.
              --max-pages <n>      Audit at most n pages (1-500). URL audits only. Default 25.
              --concurrency <n>    Link integrity and page requests in flight at once (1-16).
                                   URL audits only. Default 4.
              --no-links           Skip the sitemap URL and canonical link check. URL audits only.
              --no-markdown        Skip the Markdown content negotiation check. URL audits only.
              --allow-private-hosts  Allow loopback and private network targets. URL audits only.
              --quiet              Print nothing; the exit code carries the answer.
              -h, --help           Show this help.
              --version            Show the tool version.

            Exit codes:
              0  the audit passed (no errors and the score met --fail-under)
              1  the audit failed
              2  the arguments were invalid

            """;
        internal const int UsageError = 2;

        /// <summary>Parses the command line.</summary>
        /// <param name="args">The command line, without the executable name.</param>
        /// <returns>The parsed options. An invalid argument throws.</returns>
        /// <exception cref="ArgumentException">An option is unknown or has no valid value, or two URLs are given.</exception>
        internal static SeoCliOptions Parse(string[] args)
        {
            SeoCliOptions options = new SeoCliOptions();
            int start = args.Length > 0 && string.Equals(args[0], "audit", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            for (int i = start; i < args.Length; i++)
            {
                ApplyArgument(options, args, ref i);
            }
            if (options.Pages && (options.PageUrls.Count > 0 || options.UrlFile != null))
            {
                throw new ArgumentException("--pages cannot be combined with --page-url or --url-file.");
            }
            return options;
        }

        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command line, without the executable name.</param>
        /// <param name="output">Standard output.</param>
        /// <param name="error">Standard error.</param>
        /// <param name="handler">The handler for the URL audit; it must not follow redirects itself. Null uses the audit's default.</param>
        /// <param name="resolveHost">
        /// Resolves host names for the audit's host guard (see <see cref="SeoAuditOptions.ResolveHost"/>). Null uses the
        /// system resolver; tests pass a stub so they need no DNS.
        /// </param>
        /// <param name="cancellationToken">Cancels the run.</param>
        /// <returns>The process exit code: 0 passed, 1 failed, 2 invalid arguments.</returns>
        internal static async Task<int> RunAsync(
            string[] args,
            TextWriter output,
            TextWriter error,
            HttpMessageHandler? handler = null,
            Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(error);

            SeoCliOptions options;
            try
            {
                options = Parse(args);
            }
            catch (ArgumentException exception)
            {
                LogMessage.Warning("The SEO command line was rejected.", exception);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                await error.WriteLineAsync().ConfigureAwait(false);
                await error.WriteAsync(Usage).ConfigureAwait(false);
                return UsageError;
            }

            if (options.Help)
            {
                await output.WriteAsync(Usage).ConfigureAwait(false);
                return Passed;
            }
            if (options.Version)
            {
                await output.WriteLineAsync(Version()).ConfigureAwait(false);
                return Passed;
            }
            if (options.Target == null)
            {
                await error.WriteLineAsync("A directory or URL is required.").ConfigureAwait(false);
                await error.WriteLineAsync().ConfigureAwait(false);
                await error.WriteAsync(Usage).ConfigureAwait(false);
                return UsageError;
            }

            bool pageMode = options.Pages || options.PageUrls.Count > 0 || options.UrlFile != null;
            if (Directory.Exists(options.Target))
            {
                if (pageMode)
                {
                    await error.WriteLineAsync("Page flags apply only to URL audits.").ConfigureAwait(false);
                    return UsageError;
                }
                return await RunRepositoryAsync(options, options.Target, output, error).ConfigureAwait(false);
            }
            if (!options.Target.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !options.Target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                await error.WriteLineAsync("The directory does not exist: " + options.Target + ".").ConfigureAwait(false);
                await error.WriteLineAsync().ConfigureAwait(false);
                await error.WriteAsync(Usage).ConfigureAwait(false);
                return UsageError;
            }

            SeoAuditOptions auditOptions = new SeoAuditOptions
            {
                CheckMarkdown = options.CheckMarkdown,
                CheckLinks = options.CheckLinks,
                MaxUrls = options.MaxUrls,
                Concurrency = options.Concurrency,
                AllowPrivateHosts = options.AllowPrivateHosts,
                Handler = handler,
                ResolveHost = resolveHost,
            };
            return await RunUrlAsync(options, options.Target, auditOptions, output, error, cancellationToken).ConfigureAwait(false);
        }

        private static void ApplyArgument(SeoCliOptions options, string[] args, ref int i)
        {
            string argument = args[i];
            switch (argument)
            {
                case "-h":
                case "--help":
                    options.Help = true;
                    break;
                case "--version":
                    options.Version = true;
                    break;
                case "--json":
                    options.Json = true;
                    break;
                case "--quiet":
                    options.Quiet = true;
                    break;
                case "--no-markdown":
                    options.CheckMarkdown = false;
                    break;
                case "--no-links":
                    options.CheckLinks = false;
                    break;
                case "--allow-private-hosts":
                    options.AllowPrivateHosts = true;
                    break;
                default:
                    ApplyValue(options, args, ref i, argument);
                    break;
            }
        }

        private static void ApplyValue(SeoCliOptions options, string[] args, ref int i, string argument)
        {
            switch (argument)
            {
                case "--fail-under":
                    options.FailUnder = ParseScore(Next(args, ref i, argument));
                    break;
                case "--timeout":
                    options.Timeout = ParseTimeout(Next(args, ref i, argument));
                    break;
                case "--max-urls":
                    options.MaxUrls = ParseMaxUrls(Next(args, ref i, argument));
                    break;
                case "--pages":
                    options.Pages = true;
                    break;
                case "--page-url":
                    options.PageUrls.Add(ParsePageUrl(Next(args, ref i, argument)));
                    break;
                case "--url-file":
                    options.UrlFile = ParseUrlFile(Next(args, ref i, argument));
                    break;
                case "--max-pages":
                    options.MaxPages = ParseMaxPages(Next(args, ref i, argument));
                    break;
                case "--concurrency":
                    options.Concurrency = ParseConcurrency(Next(args, ref i, argument));
                    break;
                default:
                    SetTarget(options, argument);
                    break;
            }
        }

        private static bool HasErrors(SitePageAuditResult result)
        {
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (result.Findings[i].Severity == SeoSeverity.Error)
                {
                    return true;
                }
            }
            for (int i = 0; i < result.Pages.Count; i++)
            {
                PageAuditEntry page = result.Pages[i];
                for (int j = 0; j < page.Findings.Count; j++)
                {
                    if (page.Findings[j].Severity == SeoSeverity.Error)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string Next(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException(option + " needs a value.");
            }
            index++;
            return args[index];
        }

        private static int ParseConcurrency(string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int concurrency)
                || concurrency < 1
                || concurrency > 16)
            {
                throw new ArgumentException("--concurrency needs a whole number from 1 to 16.");
            }
            return concurrency;
        }

        private static int ParseMaxPages(string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int maxPages)
                || maxPages < 1
                || maxPages > 500)
            {
                throw new ArgumentException("--max-pages needs a whole number from 1 to 500.");
            }
            return maxPages;
        }

        private static int ParseMaxUrls(string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int maxUrls) || maxUrls < 0)
            {
                throw new ArgumentException("--max-urls needs a whole number that is 0 or more.");
            }
            return maxUrls;
        }

        private static string ParsePageUrl(string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? parsed)
                || (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    && !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                throw new ArgumentException("--page-url needs an absolute http or https URL.");
            }
            return value;
        }

        private static int ParseScore(string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int score) || score < 0 || score > 100)
            {
                throw new ArgumentException("--fail-under needs a score from 0 to 100.");
            }
            return score;
        }

        private static TimeSpan ParseTimeout(string value)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)
                || seconds <= 0
                || seconds > 600)
            {
                throw new ArgumentException("--timeout needs a number of seconds from 0 to 600.");
            }
            return TimeSpan.FromSeconds(seconds);
        }

        private static string ParseUrlFile(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("--url-file needs a path.");
            }
            return value;
        }

        private static void ReadUrlFile(string path, List<string> urls)
        {
            try
            {
                foreach (string line in File.ReadLines(path))
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    urls.Add(trimmed);
                }
            }
            catch (IOException exception)
            {
                LogMessage.Warning("The URL file " + path + " could not be read.", exception);
                throw new ArgumentException("The URL file could not be read: " + exception.Message, nameof(path), exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("The URL file " + path + " could not be read: access denied.", exception);
                throw new ArgumentException("The URL file could not be read: " + exception.Message, nameof(path), exception);
            }
        }

        private static async Task<int> RunPagesAsync(SeoCliOptions options, string target, SeoAuditOptions auditOptions, List<string> pageUrls, TextWriter output, CancellationToken cancellationToken)
        {
            PageAuditOptions pageOptions = new PageAuditOptions
            {
                Source = options.Pages ? PageSource.Sitemap : PageSource.List,
                Urls = options.Pages ? null : pageUrls,
                MaxPages = options.MaxPages,
                Concurrency = options.Concurrency,
            };
            SitePageAuditResult pageResult = await SeoAudit.CheckPagesAsync(
                target, auditOptions, pageOptions, cancellationToken).ConfigureAwait(false);

            bool pagePassed = !HasErrors(pageResult)
                && (options.FailUnder == null
                    || (pageResult.Score >= options.FailUnder.Value
                        && (pageResult.Summary.PageScoreMin == null
                            || pageResult.Summary.PageScoreMin.Value >= options.FailUnder.Value)));
            if (!options.Quiet)
            {
                if (options.Json)
                {
                    await output.WriteLineAsync(pageResult.ToJson()).ConfigureAwait(false);
                }
                else
                {
                    await output.WriteAsync(pageResult.ToText()).ConfigureAwait(false);
                }
            }
            return pagePassed ? Passed : Failed;
        }

        private static async Task<int> RunRepositoryAsync(SeoCliOptions options, string target, TextWriter output, TextWriter error)
        {
            try
            {
                RepositoryAuditResult repository = RepositoryAudit.Check(target);
                bool repositoryPassed = repository.Report.Passed
                    && (options.FailUnder == null || repository.Report.Score >= options.FailUnder.Value);
                if (!options.Quiet)
                {
                    if (options.Json)
                    {
                        await output.WriteLineAsync(repository.ToJson()).ConfigureAwait(false);
                    }
                    else
                    {
                        await output.WriteAsync(repository.ToText()).ConfigureAwait(false);
                    }
                }
                return repositoryPassed ? Passed : Failed;
            }
            catch (ArgumentException exception)
            {
                LogMessage.Warning("The repository audit arguments were rejected.", exception);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return UsageError;
            }
            catch (IOException exception)
            {
                LogMessage.Warning("The repository audit could not read the repository.", exception);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return UsageError;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("The repository audit was denied access to the repository.", exception);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return UsageError;
            }
        }

        private static async Task<int> RunSiteAsync(SeoCliOptions options, string target, SeoAuditOptions auditOptions, TextWriter output, CancellationToken cancellationToken)
        {
            SeoAuditResult result = await SeoAudit.CheckAsync(target, auditOptions, cancellationToken).ConfigureAwait(false);

            bool passed = result.Report.Passed
                && (options.FailUnder == null || result.Report.Score >= options.FailUnder.Value);
            if (!options.Quiet)
            {
                if (options.Json)
                {
                    await output.WriteLineAsync(result.ToJson()).ConfigureAwait(false);
                }
                else
                {
                    await output.WriteAsync(result.ToText()).ConfigureAwait(false);
                }
            }
            return passed ? Passed : Failed;
        }

        private static async Task<int> RunUrlAsync(SeoCliOptions options, string target, SeoAuditOptions auditOptions, TextWriter output, TextWriter error, CancellationToken cancellationToken)
        {
            List<string> pageUrls = new List<string>(options.PageUrls);
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                timeout.CancelAfter(options.Timeout);
                try
                {
                    if (options.UrlFile != null)
                    {
                        ReadUrlFile(options.UrlFile, pageUrls);
                    }
                    if (options.Pages || pageUrls.Count > 0 || options.UrlFile != null)
                    {
                        return await RunPagesAsync(options, target, auditOptions, pageUrls, output, timeout.Token).ConfigureAwait(false);
                    }
                    return await RunSiteAsync(options, target, auditOptions, output, timeout.Token).ConfigureAwait(false);
                }
                catch (ArgumentException exception)
                {
                    LogMessage.Warning("The site audit arguments were rejected.", exception);
                    await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                    await error.WriteLineAsync().ConfigureAwait(false);
                    await error.WriteAsync(Usage).ConfigureAwait(false);
                    return UsageError;
                }
                catch (OperationCanceledException exception)
                {
                    LogMessage.Warning("The site audit did not finish within " + options.Timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.", exception);
                    await error.WriteLineAsync("The audit did not finish within " + options.Timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.").ConfigureAwait(false);
                    return Failed;
                }
            }
        }

        private static void SetTarget(SeoCliOptions options, string argument)
        {
            if (argument.StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException("Unknown option: " + argument + ".");
            }
            if (options.Target != null)
            {
                throw new ArgumentException("Only one directory or URL can be audited at a time.");
            }
            options.Target = argument;
        }

        private static string Version()
        {
            AssemblyInformationalVersionAttribute? attribute = typeof(SeoCli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            string version = "1.0.0";
            if (attribute != null && attribute.InformationalVersion != null)
            {
                version = attribute.InformationalVersion;
            }
            int plus = version.IndexOf('+');
            return plus < 0 ? version : version.Substring(0, plus);
        }
    }
}

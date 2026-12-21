// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Ptr;
using AnointedAutomation.Deliverability.Readiness;
using AnointedAutomation.Deliverability.Spf;
using AnointedAutomation.Deliverability.TenDlc;
using AnointedAutomation.Deliverability.Unsubscribe;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Deliverability.Cli
{
    /// <summary>The command a run carries out. <see cref="None"/> is the undetermined value and a run never dispatches it.</summary>
    internal enum CliCommand
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Check a sending domain.</summary>
        Check = 1,

        /// <summary>Check the unsubscribe headers of a message.</summary>
        Headers = 2,

        /// <summary>Check a 10DLC campaign registration.</summary>
        Sms = 3
    }

    /// <summary>
    /// The parsed command line. Every value has meaning: <see cref="Profile"/> is marketing or transactional and is never
    /// chosen by the tool, and a null <see cref="SpamRatePercent"/> or <see cref="TimeoutMs"/> means the caller did not
    /// give them, not a hidden default.
    /// </summary>
    internal sealed class DeliverabilityCliOptions
    {
        internal bool Bulk { get; set; }

        internal CliCommand Command { get; set; }

        internal bool DiscoverSelectors { get; set; }

        internal int? FailUnder { get; set; }

        internal bool Help { get; set; }

        internal bool Json { get; set; }

        internal List<string> Nameservers { get; } = new List<string>();

        internal MessageKind Profile { get; set; }

        internal bool ProfileGiven { get; set; }

        internal List<string> Selectors { get; } = new List<string>();

        internal List<string> SenderIps { get; } = new List<string>();

        internal decimal? SpamRatePercent { get; set; }

        internal string? Target { get; set; }

        internal int? TimeoutMs { get; set; }

        internal bool Version { get; set; }
    }

    /// <summary>
    /// The outcome of one run: the exit code and, when an error ended the run, its cause. The cause is returned rather
    /// than kept in a static, so two runs at the same time cannot read each other's error.
    /// </summary>
    internal sealed class CliRunResult
    {
        /// <summary>Creates the outcome.</summary>
        /// <param name="exitCode">The process exit code.</param>
        /// <param name="cause">The message of the error that ended the run, or null when no error ended it.</param>
        internal CliRunResult(int exitCode, string? cause)
        {
            ExitCode = exitCode;
            Cause = cause;
        }

        /// <summary>The cause of the error that ended the run, or null when the run ended normally.</summary>
        internal string? Cause { get; }

        /// <summary>The process exit code: 0 passed, 1 failed, 2 invalid arguments.</summary>
        internal int ExitCode { get; }
    }

    /// <summary>
    /// The <c>anointed-deliverability</c> tool: runs the <c>check</c>, <c>headers</c> and <c>sms</c> commands over one
    /// <see cref="IDnsResolver"/> and prints the findings as readable text or JSON. Kept out of <see cref="Program"/> so
    /// tests can drive it with a fake resolver, a stdin string and captured writers.
    /// </summary>
    internal static class DeliverabilityCli
    {

        private const string CommandRequired = "A command is required.";
        private const string DefaultFix = "Follow the linked document and run the check again.";
        private const int ErrorPenalty = 20;

        /// <summary>The exit code of a check that failed.</summary>
        internal const int Failed = 1;
        /// <summary>The exit code of a check that passed.</summary>
        internal const int Passed = 0;

        private const int StartScore = 100;

        /// <summary>The help text.</summary>
        internal const string Usage =
            """
            Usage: anointed-deliverability <command> [options]

            anointed-deliverability checks a sending domain before anything is sent.

            Commands:
              check <domain>                  Check SPF, DKIM, DMARC, reverse DNS and bulk-sender readiness.
              headers <file|->                Check the List-Unsubscribe and RFC 8058 one-click headers of a message.
              sms <registration.json>         Check a 10DLC campaign registration before it is submitted.

            Options:
              --selector <s>                  DKIM selector to read at <s>._domainkey.<domain> (repeatable).
              --discover-selectors            Also try a fixed list of common DKIM selectors.
              --sender-ip <ip>                Check the forward and reverse DNS of a sending IP (repeatable).
              --marketing                     The mail is marketing, so the RFC 8058 one-click rules apply.
              --transactional                 The mail is transactional.
              --bulk                          The sender sends bulk mail.
              --spam-rate <n>                 Complaint rate in percent, a number from 0 to 100.
              --nameserver <ip>               DNS server to query (repeatable). Default the system servers.
              --timeout <ms>                  Timeout for each DNS query in milliseconds. Default the recommended 5000.
              --json                          Print the machine readable report instead of readable text.
              --fail-under <n>                Exit 1 when the score is below n (0-100).
              -h, --help                      Show this help.
              --version                       Show the tool version.

            check needs --marketing or --transactional, and --selector or --discover-selectors.
            headers defaults to the marketing rules; --transactional checks the transactional rules.

            Exit codes:
              0  the check passed (no error finding and the score met --fail-under)
              1  the check failed
              2  the arguments were invalid

            """;

        /// <summary>The exit code of an invalid command line.</summary>
        internal const int UsageError = 2;
        private const int WarningPenalty = 5;

        private static readonly Dictionary<string, string> Fixes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "campaign.age-gated", "Remove the age-gated content, or accept the manual carrier review it brings." },
            { "campaign.charity-needs-ein", "Add the charity's EIN to the registration." },
            { "campaign.description-vague", "Replace the description with a specific sentence about what the messages contain." },
            { "campaign.frequency-missing", "State how often the messages arrive, for example 2 per week." },
            { "campaign.help-missing", "Add the HELP keyword and the help response text the recipient receives." },
            { "campaign.links-not-in-samples", "Include one declared link in a sample message, as the recipient sees it." },
            { "campaign.links-undeclared", "Declare every link that appears in a sample message, or remove it." },
            { "campaign.opt-in-unproven", "Add the opt-in evidence: the text, form or URL the recipient agreed to." },
            { "campaign.opt-out-keywords", "List the opt-out keywords the campaign accepts, including STOP." },
            { "campaign.privacy-missing", "Add the privacy policy URL the opt-in shows." },
            { "campaign.privacy-no-sms-statement", "Add a sentence to the privacy policy that says the number is not sold or shared for SMS marketing." },
            { "campaign.privacy-text-not-supplied", "Supply the privacy policy text so it can be reviewed with the registration." },
            { "campaign.prohibited-content", "Remove sex, hate, alcohol, firearms or tobacco content, which carriers do not allow." },
            { "campaign.public-shortener", "Replace the public URL shortener link with a branded link on your own domain." },
            { "campaign.sample-missing-brand", "Name the brand in every sample message, so the recipient knows who is texting." },
            { "campaign.sample-missing-opt-out", "Add reply STOP to every sample message." },
            { "campaign.sample-use-case-mismatch", "Make the samples match the registered use case, or change the use case." },
            { "campaign.samples-too-few", "Add sample messages until the registration has between 2 and 5." },
            { "campaign.samples-too-many", "Cut the sample messages down to at most 5." },
            { "campaign.terms-missing", "Add the terms URL the opt-in shows." },
            { "campaign.url-not-https", "Change every http link to https." },
            { "campaign.use-case-missing", "Add the registered use case, for example Marketing or Account Notifications." },
            { "dkim.cname-chain-too-long", "Point the selector name at the DKIM key with one CNAME, or publish the key record directly." },
            { "dkim.dns-error", "Check that the selector name answers, then run the check again." },
            { "dkim.key-revoked", "Publish the new public key in p=, or remove the selector from your signing setup." },
            { "dkim.key-short", "Generate a 2048-bit RSA key and publish its public key." },
            { "dkim.key-too-short", "Generate a 2048-bit RSA key and publish its public key." },
            { "dkim.key-type", "Use an rsa or ed25519 key in the k= tag." },
            { "dkim.none-found", "Publish the DKIM public key for the selector you sign with, or sign mail with DKIM." },
            { "dkim.selector-missing", "Publish the DKIM public key at the selector name, or pass the selector your mail is signed with." },
            { "dkim.sha1-only", "Sign with rsa-sha256, because rsa-sha1 is deprecated." },
            { "dkim.syntax", "Replace the record with a DKIM key record that has a v=DKIM1 tag and a p= public key." },
            { "dkim.test-mode", "Remove t=y once the key is in production." },
            { "dmarc.alignment-invalid", "Set adkim and aspf to r or s." },
            { "dmarc.dns-error", "Check that _dmarc answers, then run the check again." },
            { "dmarc.missing", "Publish one v=DMARC1 TXT record at _dmarc with a p= policy and a rua= address." },
            { "dmarc.multiple-records", "Keep one v=DMARC1 TXT record at _dmarc." },
            { "dmarc.no-rua", "Add a rua=mailto: address that accepts aggregate reports." },
            { "dmarc.pct-partial", "Raise pct= to 100 once the reports show no failure." },
            { "dmarc.policy-invalid", "Set p= to none, quarantine or reject." },
            { "dmarc.policy-none", "Move the policy to p=quarantine, then to p=reject once the reports are clean." },
            { "dmarc.report-uri-scheme", "Use a mailto: or https: report address." },
            { "dmarc.report-uri-unauthorized", "Point rua= at a host that authorizes the domain in its DMARC record." },
            { "dmarc.subdomain-weaker", "Set sp= to the same policy as p=, or remove sp= so p= applies." },
            { "dmarc.syntax", "Remove or correct the tag the message names, then check the record again." },
            { "ptr.missing", "Ask your host to set a PTR record for the sending address." },
            { "ptr.not-forward-confirmed", "Make the PTR name resolve back to the sending address." },
            { "readiness.not-assessed", "Supply the input the requirement needs, so it is checked instead of skipped." },
            { "readiness.requirement-failed", "Fix the requirement named in the finding, then run the check again." },
            { "spf.all-neutral", "End the record with -all or ~all so receivers get a verdict." },
            { "spf.all-pass", "End the record with -all so unlisted hosts are not authorized." },
            { "spf.all-softfail", "Keep ~all only while you test, then move to -all." },
            { "spf.dns-error", "Check that the name answers, then run the check again." },
            { "spf.include-loop", "Break the loop by giving one domain a record that does not include the other." },
            { "spf.include-missing", "Publish an SPF record at the include target, or remove the include term." },
            { "spf.lookup-traversal-capped", "Flatten the includes so the whole tree can be checked." },
            { "spf.macros-not-evaluated", "Replace the macro with the literal hosts it expands to." },
            { "spf.missing", "Publish one v=spf1 TXT record that lists the hosts you send from and ends with -all." },
            { "spf.multiple-records", "Merge the SPF records into one v=spf1 record at the domain." },
            { "spf.no-all", "End the record with -all, or add a redirect term." },
            { "spf.ptr-used", "Replace the ptr term with ip4 or include terms, because reverse DNS is unreliable." },
            { "spf.ranges-truncated", "Flatten fewer includes so the authorized ranges stay under 500 entries." },
            { "spf.record-large", "Shorten the record by flattening includes into ip4 and ip6 terms." },
            { "spf.redirect-ignored", "Remove the redirect term or the all term, because a redirect after all is never used." },
            { "spf.syntax", "Remove or correct the token the message names, then check the record with an SPF tester." },
            { "spf.too-many-lookups", "Flatten the includes into ip4 and ip6 terms so the record needs at most 10 lookups." },
            { "spf.too-many-mx-hosts", "Replace the mx term with explicit ip4 or ip6 terms for the hosts that send mail." },
            { "spf.too-many-void-lookups", "Remove the include or a terms that point at names with no record." },
            { "unsub.duplicate-header", "Keep one List-Unsubscribe header." },
            { "unsub.http-uri", "Change the http URI to https." },
            { "unsub.missing", "Add a List-Unsubscribe header with an https URI." },
            { "unsub.multiple-https", "Keep one https URI." },
            { "unsub.no-dkim-signature", "Sign the message with DKIM." },
            { "unsub.no-https", "Use an https URI in List-Unsubscribe." },
            { "unsub.no-post-header", "Add List-Unsubscribe-Post: List-Unsubscribe=One-Click." },
            { "unsub.not-signed", "Add list-unsubscribe and list-unsubscribe-post to the DKIM-Signature h= tag." },
            { "unsub.post-value", "Set the value to exactly List-Unsubscribe=One-Click." },
            { "unsub.signature-not-verified", "Verify the signature with your mail provider before you send." },
            { "unsub.syntax", "Write the header as comma separated <URI> entries." }
        };

        /// <summary>Gives the one sentence fix for a finding code.</summary>
        /// <param name="code">The finding code.</param>
        /// <returns>The fix sentence.</returns>
        internal static string Fix(string code)
        {
            string? fix;
            if (Fixes.TryGetValue(code, out fix) && fix != null)
            {
                return fix;
            }
            return DefaultFix;
        }

        /// <summary>Parses the command line.</summary>
        /// <param name="args">The command line, without the executable name.</param>
        /// <returns>The parsed options. An invalid argument throws.</returns>
        /// <exception cref="ArgumentException">A command or value is missing, unknown, repeated where it cannot be, or out of range.</exception>
        internal static DeliverabilityCliOptions Parse(string[] args)
        {
            DeliverabilityCliOptions options = new DeliverabilityCliOptions();
            for (int i = 0; i < args.Length; i++)
            {
                ParseCommand(options, args, ref i);
            }

            if (options.Help || options.Version)
            {
                return options;
            }
            ValidateCommand(options);
            ValidateMode(options);
            ValidateCheckOptions(options);
            if (string.Equals(options.Target, "-", StringComparison.Ordinal) && options.Command != CliCommand.Headers)
            {
                throw new ArgumentException("- reads standard input for headers only.");
            }
            if (options.Command == CliCommand.Headers && options.Profile == MessageKind.None)
            {
                options.Profile = MessageKind.Marketing;
            }
            return options;
        }

        /// <summary>Writes the JSON report.</summary>
        /// <param name="options">The parsed command line.</param>
        /// <param name="score">The score for a <c>check</c> run, or null for the headers and sms commands.</param>
        /// <param name="findings">The findings, already sorted.</param>
        /// <param name="errorCount">Number of error findings.</param>
        /// <param name="warningCount">Number of warning findings.</param>
        /// <param name="infoCount">Number of info findings.</param>
        /// <returns>The JSON text, without a final newline.</returns>
        internal static string RenderJson(
            DeliverabilityCliOptions options,
            int? score,
            IReadOnlyList<DeliverabilityFinding> findings,
            int errorCount,
            int warningCount,
            int infoCount)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    writer.WriteStartObject();
                    writer.WriteString("command", CommandText(options.Command));
                    writer.WriteString("target", options.Target);
                    if (score != null)
                    {
                        writer.WriteNumber("score", score.Value);
                    }
                    writer.WriteBoolean("passed", errorCount == 0);
                    writer.WriteNumber("errorCount", errorCount);
                    writer.WriteNumber("warningCount", warningCount);
                    writer.WriteNumber("infoCount", infoCount);
                    writer.WriteStartArray("findings");
                    for (int i = 0; i < findings.Count; i++)
                    {
                        DeliverabilityFinding finding = findings[i];
                        writer.WriteStartObject();
                        writer.WriteString("code", finding.Code);
                        writer.WriteString("severity", SeverityName(finding.Severity));
                        writer.WriteString("message", finding.Message);
                        writer.WriteString("evidence", finding.Evidence);
                        writer.WriteString("docUrl", finding.DocUrl);
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Writes the readable report.</summary>
        /// <param name="options">The parsed command line.</param>
        /// <param name="score">The score for a <c>check</c> run, or null for the headers and sms commands.</param>
        /// <param name="findings">The findings, already sorted.</param>
        /// <returns>The text, ending in one newline.</returns>
        internal static string RenderText(
            DeliverabilityCliOptions options,
            int? score,
            IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            StringBuilder text = new StringBuilder();
            if (score != null)
            {
                text.Append("Sender profile: bulk=");
                text.Append(options.Bulk ? "true" : "false");
                text.Append(", ");
                text.Append(options.Profile == MessageKind.Transactional ? "transactional" : "marketing");
                text.Append('\n');
                text.Append("Score: ");
                text.Append(score.Value.ToString(CultureInfo.InvariantCulture));
                text.Append("/100\n");
            }

            if (findings.Count > 0 && score != null)
            {
                text.Append('\n');
            }
            for (int i = 0; i < findings.Count; i++)
            {
                DeliverabilityFinding finding = findings[i];
                text.Append(SeverityText(finding.Severity));
                text.Append(' ');
                text.Append(finding.Code);
                text.Append(": ");
                text.Append(finding.Message);
                text.Append('\n');
                text.Append(" Fix: ");
                text.Append(Fix(finding.Code));
                text.Append('\n');
                text.Append(" See: ");
                text.Append(finding.DocUrl);
                text.Append('\n');
                if (i + 1 < findings.Count)
                {
                    text.Append('\n');
                }
            }
            return text.ToString();
        }

        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command line, without the executable name.</param>
        /// <param name="input">Standard input, read by <c>headers -</c>.</param>
        /// <param name="output">Standard output.</param>
        /// <param name="error">Standard error.</param>
        /// <param name="createResolver">Builds the resolver a <c>check</c> run uses, from the parsed <c>--nameserver</c> and <c>--timeout</c> values. A test passes a fake.</param>
        /// <param name="cancellationToken">Cancels the run.</param>
        /// <returns>The exit code and the cause of the error that ended the run, if any.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static async Task<CliRunResult> RunAsync(
            string[] args,
            TextReader input,
            TextWriter output,
            TextWriter error,
            Func<DeliverabilityCliOptions, IDnsResolver> createResolver,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(error);
            ArgumentNullException.ThrowIfNull(createResolver);

            DeliverabilityCliOptions options;
            try
            {
                options = Parse(args);
            }
            catch (ArgumentException exception)
            {
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                await error.WriteLineAsync().ConfigureAwait(false);
                await error.WriteAsync(Usage).ConfigureAwait(false);
                return new CliRunResult(UsageError, exception.Message);
            }

            if (options.Help)
            {
                await output.WriteAsync(Usage).ConfigureAwait(false);
                return new CliRunResult(Passed, null);
            }
            if (options.Version)
            {
                return await WriteVersionAsync(output, error).ConfigureAwait(false);
            }

            switch (options.Command)
            {
                case CliCommand.Check:
                    return await RunCheckCommandAsync(options, output, error, createResolver, cancellationToken).ConfigureAwait(false);

                case CliCommand.Headers:
                    return await RunHeadersCommandAsync(options, output, error, input).ConfigureAwait(false);

                case CliCommand.Sms:
                    return await RunSmsCommandAsync(options, output, error).ConfigureAwait(false);

                default:
                    await LogAsync(error, CommandRequired).ConfigureAwait(false);
                    await error.WriteLineAsync(CommandRequired).ConfigureAwait(false);
                    await error.WriteLineAsync().ConfigureAwait(false);
                    await error.WriteAsync(Usage).ConfigureAwait(false);
                    return new CliRunResult(UsageError, CommandRequired);
            }
        }

        /// <summary>
        /// Turns the counts into the 0 to 100 score the tool prints: 100 points, less 20 per error and 5 per warning,
        /// never below zero. An info finding changes nothing, because it is worth knowing and not a problem.
        /// </summary>
        /// <param name="errorCount">Number of error findings.</param>
        /// <param name="warningCount">Number of warning findings.</param>
        /// <returns>The score from 0 to 100.</returns>
        internal static int Score(int errorCount, int warningCount)
        {
            int score = StartScore - (errorCount * ErrorPenalty) - (warningCount * WarningPenalty);
            return score < 0 ? 0 : score;
        }

        /// <summary>Gives the JSON command name.</summary>
        /// <param name="command">The command.</param>
        /// <returns>check, headers or sms.</returns>
        private static string CommandText(CliCommand command)
        {
            if (command == CliCommand.Check)
            {
                return "check";
            }
            if (command == CliCommand.Headers)
            {
                return "headers";
            }
            return "sms";
        }

        /// <summary>Logs the handled error at Warning through AnointedAutomation.Logging, then writes the same line for the user.</summary>
        /// <param name="error">Standard error.</param>
        /// <param name="message">The message.</param>
        private static async Task LogAsync(TextWriter error, string message)
        {
            LogMessage.Warning(message);
            await error.WriteLineAsync("warning: " + message).ConfigureAwait(false);
        }

        /// <summary>Logs the handled error and the exception behind it at Warning, then writes the line for the user.</summary>
        /// <param name="error">Standard error.</param>
        /// <param name="message">The message.</param>
        /// <param name="exception">The cause the log keeps.</param>
        private static async Task LogAsync(TextWriter error, string message, Exception exception)
        {
            LogMessage.Warning(message, exception);
            await error.WriteLineAsync("warning: " + message).ConfigureAwait(false);
        }

        /// <summary>Logs at Warning, through LogAsync, a file that could not be read with the cause, writes it for the user and returns a usage error.</summary>
        /// <param name="error">Standard error.</param>
        /// <param name="target">The path or <c>-</c> the run tried to read.</param>
        /// <param name="exception">The failure.</param>
        /// <returns>The outcome.</returns>
        private static async Task<CliRunResult> LogUsageFailureAsync(TextWriter error, string? target, Exception exception)
        {
            string cause = "Cannot read " + target + ": " + exception.Message;
            await LogAsync(error, cause, exception).ConfigureAwait(false);
            await error.WriteLineAsync(cause).ConfigureAwait(false);
            return new CliRunResult(UsageError, cause);
        }

        /// <summary>Reads the value of an option.</summary>
        /// <param name="args">The command line.</param>
        /// <param name="index">The option's index; advanced past the value.</param>
        /// <param name="option">The option name, for the message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The option has no value.</exception>
        private static string Next(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException(option + " needs a value.");
            }
            index++;
            return args[index];
        }

        private static void ParseCommand(DeliverabilityCliOptions options, string[] args, ref int i)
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
                case "check":
                    SetCommand(options, CliCommand.Check, argument);
                    break;
                case "headers":
                    SetCommand(options, CliCommand.Headers, argument);
                    break;
                case "sms":
                    SetCommand(options, CliCommand.Sms, argument);
                    break;
                default:
                    ParseDnsOption(options, args, ref i);
                    break;
            }
        }

        private static void ParseDnsOption(DeliverabilityCliOptions options, string[] args, ref int i)
        {
            string argument = args[i];
            switch (argument)
            {
                case "--selector":
                    options.Selectors.Add(Next(args, ref i, argument));
                    break;
                case "--discover-selectors":
                    options.DiscoverSelectors = true;
                    break;
                case "--sender-ip":
                    options.SenderIps.Add(Next(args, ref i, argument));
                    break;
                case "--nameserver":
                    options.Nameservers.Add(Next(args, ref i, argument));
                    break;
                case "--timeout":
                    options.TimeoutMs = ParseTimeout(Next(args, ref i, argument));
                    break;
                default:
                    ParseProfile(options, args, ref i);
                    break;
            }
        }

        private static void ParseProfile(DeliverabilityCliOptions options, string[] args, ref int i)
        {
            string argument = args[i];
            switch (argument)
            {
                case "--marketing":
                    SetProfile(options, MessageKind.Marketing);
                    break;
                case "--transactional":
                    SetProfile(options, MessageKind.Transactional);
                    break;
                case "--bulk":
                    options.Bulk = true;
                    break;
                case "--spam-rate":
                    options.SpamRatePercent = ParseSpamRate(Next(args, ref i, argument));
                    break;
                case "--json":
                    options.Json = true;
                    break;
                case "--fail-under":
                    options.FailUnder = ParseScore(Next(args, ref i, argument));
                    break;
                default:
                    SetTarget(options, argument);
                    break;
            }
        }

        /// <summary>Reads <c>--fail-under</c>.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The score.</returns>
        /// <exception cref="ArgumentException">The value is not a whole number from 0 to 100.</exception>
        private static int ParseScore(string value)
        {
            int score;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out score) || score < 0 || score > 100)
            {
                throw new ArgumentException("--fail-under needs a score from 0 to 100.");
            }
            return score;
        }

        /// <summary>Reads <c>--spam-rate</c>.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The rate in percent.</returns>
        /// <exception cref="ArgumentException">The value is not a number from 0 to 100.</exception>
        private static decimal ParseSpamRate(string value)
        {
            decimal rate;
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out rate) || rate < 0 || rate > 100)
            {
                throw new ArgumentException("--spam-rate needs a number from 0 to 100.");
            }
            return rate;
        }

        /// <summary>Reads <c>--timeout</c>.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The timeout in milliseconds.</returns>
        /// <exception cref="ArgumentException">The value is not a whole number above zero.</exception>
        private static int ParseTimeout(string value)
        {
            int timeout;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out timeout) || timeout <= 0)
            {
                throw new ArgumentException("--timeout needs a whole number of milliseconds above 0.");
            }
            return timeout;
        }

        /// <summary>Runs every check the <c>check</c> command needs and merges the findings into one report.</summary>
        /// <param name="options">The parsed command line.</param>
        /// <param name="createResolver">Builds the resolver from the parsed nameserver and timeout values.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The merged report.</returns>
        /// <exception cref="ArgumentException">A selector, sender address or nameserver is not usable.</exception>
        /// <exception cref="InvalidOperationException">The machine reports no DNS server.</exception>
        private static async Task<DeliverabilityReport> RunCheckAsync(
            DeliverabilityCliOptions options,
            Func<DeliverabilityCliOptions, IDnsResolver> createResolver,
            CancellationToken ct)
        {
            DeliverabilityReport report = new DeliverabilityReport();
            IDnsResolver resolver = createResolver(options);

            SpfResult spf = await SpfChecker.CheckAsync(options.Target!, resolver, ct).ConfigureAwait(false);
            DkimResult dkim = await DkimChecker.CheckAsync(
                options.Target!,
                options.Selectors,
                new DkimCheckOptions { DiscoverCommonSelectors = options.DiscoverSelectors },
                resolver,
                ct).ConfigureAwait(false);

            // The tool has no public suffix list, so the domain is its own organizational domain. A guessed boundary is
            // wrong for suffixes such as co.uk, and DMARC reads the domain's own record either way.
            DmarcResult dmarc = await DmarcChecker.CheckAsync(options.Target!, options.Target!, resolver, ct).ConfigureAwait(false);

            PtrResult? ptr = null;
            if (options.SenderIps.Count > 0)
            {
                List<IPAddress> addresses = new List<IPAddress>(options.SenderIps.Count);
                for (int i = 0; i < options.SenderIps.Count; i++)
                {
                    IPAddress? address;
                    if (!IPAddress.TryParse(options.SenderIps[i], out address) || address == null)
                    {
                        throw new ArgumentException("--sender-ip needs an IP address: " + options.SenderIps[i] + " is not one.");
                    }
                    addresses.Add(address);
                }
                ptr = await PtrChecker.CheckAsync(addresses, resolver, ct).ConfigureAwait(false);
            }

            SenderProfile profile = new SenderProfile(
                options.Bulk ? SenderVolume.Bulk : SenderVolume.NonBulk,
                options.Profile,
                options.SpamRatePercent);
            ReadinessReport readiness = ReadinessScorer.LoadDefault().Score(
                new ReadinessInput(spf, dkim, dmarc, null, ptr),
                profile);

            report.AddRange(spf.Findings);
            report.AddRange(dkim.Findings);
            report.AddRange(dmarc.Findings);
            if (ptr != null)
            {
                report.AddRange(ptr.Findings);
            }
            report.AddRange(readiness.Findings);
            return report;
        }

        private static async Task<CliRunResult> RunCheckCommandAsync(DeliverabilityCliOptions options, TextWriter output, TextWriter error, Func<DeliverabilityCliOptions, IDnsResolver> createResolver, CancellationToken cancellationToken)
        {
            DeliverabilityReport report;
            try
            {
                report = await RunCheckAsync(options, createResolver, cancellationToken).ConfigureAwait(false);
            }
            catch (ArgumentException exception)
            {
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                await error.WriteLineAsync().ConfigureAwait(false);
                await error.WriteAsync(Usage).ConfigureAwait(false);
                return new CliRunResult(UsageError, exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                // A machine with no system DNS server lands here; the caller can pass --nameserver instead.
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return new CliRunResult(UsageError, exception.Message);
            }
            catch (IOException exception)
            {
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return new CliRunResult(UsageError, exception.Message);
            }
            return await WriteReportAsync(options, output, report).ConfigureAwait(false);
        }

        /// <summary>Reads the header block and checks it.</summary>
        /// <param name="options">The parsed command line.</param>
        /// <param name="input">Standard input, read when the target is <c>-</c>.</param>
        /// <returns>The report of the header check.</returns>
        /// <exception cref="IOException">The file cannot be read.</exception>
        /// <exception cref="UnauthorizedAccessException">The file cannot be read.</exception>
        private static async Task<DeliverabilityReport> RunHeadersAsync(DeliverabilityCliOptions options, TextReader input)
        {
            string? block;
            if (string.Equals(options.Target, "-", StringComparison.Ordinal))
            {
                block = await input.ReadToEndAsync().ConfigureAwait(false);
            }
            else
            {
                block = await File.ReadAllTextAsync(options.Target!, Encoding.UTF8).ConfigureAwait(false);
            }

            MessageKind kind = options.ProfileGiven ? options.Profile : MessageKind.Marketing;
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(block, kind);
            DeliverabilityReport report = new DeliverabilityReport();
            report.AddRange(result.Findings);
            return report;
        }

        private static async Task<CliRunResult> RunHeadersCommandAsync(DeliverabilityCliOptions options, TextWriter output, TextWriter error, TextReader input)
        {
            DeliverabilityReport report;
            try
            {
                report = await RunHeadersAsync(options, input).ConfigureAwait(false);
            }
            catch (IOException exception)
            {
                return await LogUsageFailureAsync(error, options.Target, exception).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException exception)
            {
                return await LogUsageFailureAsync(error, options.Target, exception).ConfigureAwait(false);
            }
            return await WriteReportAsync(options, output, report).ConfigureAwait(false);
        }

        /// <summary>Reads a campaign registration and checks it.</summary>
        /// <param name="options">The parsed command line.</param>
        /// <returns>The report of the preflight.</returns>
        /// <exception cref="IOException">The file cannot be read.</exception>
        /// <exception cref="UnauthorizedAccessException">The file cannot be read.</exception>
        /// <exception cref="ArgumentException">The file is empty.</exception>
        /// <exception cref="JsonException">The file is not a campaign registration.</exception>
        private static async Task<DeliverabilityReport> RunSmsAsync(DeliverabilityCliOptions options)
        {
            string json = await File.ReadAllTextAsync(options.Target!, Encoding.UTF8).ConfigureAwait(false);
            CampaignRegistration registration = CampaignRegistrationJson.Load(json);
            TenDlcResult result = TenDlcPreflight.LoadDefault().Check(registration);
            DeliverabilityReport report = new DeliverabilityReport();
            report.AddRange(result.Findings);
            return report;
        }

        private static async Task<CliRunResult> RunSmsCommandAsync(DeliverabilityCliOptions options, TextWriter output, TextWriter error)
        {
            DeliverabilityReport report;
            try
            {
                report = await RunSmsAsync(options).ConfigureAwait(false);
            }
            catch (IOException exception)
            {
                return await LogUsageFailureAsync(error, options.Target, exception).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException exception)
            {
                return await LogUsageFailureAsync(error, options.Target, exception).ConfigureAwait(false);
            }
            catch (ArgumentException exception)
            {
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return new CliRunResult(UsageError, exception.Message);
            }
            catch (JsonException exception)
            {
                string cause = "Cannot read " + options.Target + ": " + exception.Message;
                await LogAsync(error, cause, exception).ConfigureAwait(false);
                await error.WriteLineAsync(cause).ConfigureAwait(false);
                return new CliRunResult(UsageError, cause);
            }
            return await WriteReportAsync(options, output, report).ConfigureAwait(false);
        }

        /// <summary>Sets the command, rejecting a second one.</summary>
        /// <param name="options">The parsed options.</param>
        /// <param name="command">The command.</param>
        /// <param name="argument">The argument that named it.</param>
        /// <exception cref="ArgumentException">A command was already given.</exception>
        private static void SetCommand(DeliverabilityCliOptions options, CliCommand command, string argument)
        {
            if (options.Command != CliCommand.None)
            {
                throw new ArgumentException("Only one command can be given: " + argument + " is a second one.");
            }
            options.Command = command;
        }

        /// <summary>Sets the sender profile, rejecting the other one.</summary>
        /// <param name="options">The parsed options.</param>
        /// <param name="profile">Marketing or transactional.</param>
        /// <exception cref="ArgumentException">A profile was already given.</exception>
        private static void SetProfile(DeliverabilityCliOptions options, MessageKind profile)
        {
            if (options.ProfileGiven && options.Profile != profile)
            {
                throw new ArgumentException("--marketing and --transactional cannot be combined.");
            }
            options.Profile = profile;
            options.ProfileGiven = true;
        }

        private static void SetTarget(DeliverabilityCliOptions options, string argument)
        {
            if (!string.Equals(argument, "-", StringComparison.Ordinal) && argument.StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException("Unknown option: " + argument + ".");
            }
            if (options.Target != null)
            {
                throw new ArgumentException("Only one target can be given at a time.");
            }
            options.Target = argument;
        }

        /// <summary>Gives the lower-case severity of the JSON output.</summary>
        /// <param name="severity">The severity.</param>
        /// <returns>error, warning or info.</returns>
        private static string SeverityName(DeliverabilitySeverity severity)
        {
            if (severity == DeliverabilitySeverity.Error)
            {
                return "error";
            }
            if (severity == DeliverabilitySeverity.Warning)
            {
                return "warning";
            }
            return "info";
        }

        /// <summary>Gives the upper-case severity of the text output.</summary>
        /// <param name="severity">The severity.</param>
        /// <returns>ERROR, WARNING or INFO.</returns>
        private static string SeverityText(DeliverabilitySeverity severity)
        {
            if (severity == DeliverabilitySeverity.Error)
            {
                return "ERROR";
            }
            if (severity == DeliverabilitySeverity.Warning)
            {
                return "WARNING";
            }
            return "INFO";
        }

        private static void ValidateCheckOptions(DeliverabilityCliOptions options)
        {
            if (options.Command == CliCommand.Sms && options.ProfileGiven)
            {
                throw new ArgumentException("--marketing and --transactional apply only to check and headers.");
            }
            if (options.Command == CliCommand.Check)
            {
                if (!options.ProfileGiven)
                {
                    throw new ArgumentException("check needs --marketing or --transactional.");
                }
                if (options.Selectors.Count == 0 && !options.DiscoverSelectors)
                {
                    throw new ArgumentException("check needs --selector or --discover-selectors.");
                }
            }
        }

        private static void ValidateCommand(DeliverabilityCliOptions options)
        {
            if (options.Command == CliCommand.None)
            {
                throw new ArgumentException(CommandRequired);
            }
            if (options.Target == null)
            {
                if (options.Command == CliCommand.Check)
                {
                    throw new ArgumentException("A domain is required.");
                }
                if (options.Command == CliCommand.Headers)
                {
                    throw new ArgumentException("A header file or - is required.");
                }
                throw new ArgumentException("A registration file is required.");
            }
        }

        private static void ValidateMode(DeliverabilityCliOptions options)
        {
            bool checkOnly = options.Selectors.Count > 0
                || options.DiscoverSelectors
                || options.SenderIps.Count > 0
                || options.Bulk
                || options.SpamRatePercent != null
                || options.FailUnder != null;
            if (options.Command != CliCommand.Check && checkOnly)
            {
                throw new ArgumentException("The DKIM, sender, bulk, --spam-rate and --fail-under options apply only to check.");
            }
        }

        /// <summary>Gives the tool version.</summary>
        /// <returns>The assembly informational version without the build metadata.</returns>
        /// <exception cref="InvalidOperationException">The assembly carries no informational version, so no version is invented.</exception>
        private static string Version()
        {
            AssemblyInformationalVersionAttribute? attribute = typeof(DeliverabilityCli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attribute == null || string.IsNullOrWhiteSpace(attribute.InformationalVersion))
            {
                throw new InvalidOperationException("The tool assembly carries no informational version, so --version has no value to print.");
            }
            string version = attribute.InformationalVersion;
            int plus = version.IndexOf('+');
            return plus < 0 ? version : version.Substring(0, plus);
        }

        private static async Task<CliRunResult> WriteReportAsync(DeliverabilityCliOptions options, TextWriter output, DeliverabilityReport report)
        {
            IReadOnlyList<DeliverabilityFinding> findings = report.Findings;
            int errorCount = report.ErrorCount;
            int warningCount = report.WarningCount;
            int infoCount = report.InfoCount;
            int score = Score(errorCount, warningCount);

            if (options.Json)
            {
                // One final line feed on every platform, so the report reads the same way everywhere.
                await output.WriteAsync(RenderJson(options, options.Command == CliCommand.Check ? score : (int?)null, findings, errorCount, warningCount, infoCount)).ConfigureAwait(false);
                await output.WriteAsync('\n').ConfigureAwait(false);
            }
            else
            {
                await output.WriteAsync(RenderText(options, options.Command == CliCommand.Check ? score : (int?)null, findings)).ConfigureAwait(false);
            }

            bool passed = errorCount == 0;
            if (options.Command == CliCommand.Check && options.FailUnder != null && score < options.FailUnder.Value)
            {
                passed = false;
            }
            return new CliRunResult(passed ? Passed : Failed, null);
        }

        private static async Task<CliRunResult> WriteVersionAsync(TextWriter output, TextWriter error)
        {
            string version;
            try
            {
                version = Version();
            }
            catch (InvalidOperationException exception)
            {
                await LogAsync(error, exception.Message, exception).ConfigureAwait(false);
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return new CliRunResult(Failed, exception.Message);
            }
            await output.WriteLineAsync(version).ConfigureAwait(false);
            return new CliRunResult(Passed, null);
        }
    }
}

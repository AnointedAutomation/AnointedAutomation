// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Deliverability;
using AnointedAutomation.Deliverability.Checks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Cli
{
    /// <summary>
    /// The <c>anointed-deliverability</c> entry point: checks one domain's SPF, DKIM, DMARC, unsubscribe headers,
    /// bulk-sender readiness and 10DLC campaign, prints a readable or JSON report, and sets a CI exit code.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>0 when the audit passed, 1 when it has an error or misses --fail-under, 2 for invalid arguments.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> is null.</exception>
        public static int Main(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (args.Length == 1
                && (string.Equals(args[0], "--help", StringComparison.Ordinal)
                    || string.Equals(args[0], "-h", StringComparison.Ordinal)))
            {
                WriteUsage(Console.Out);
                return 0;
            }

            Options options;
            try
            {
                options = Parse(args);
            }
            catch (ArgumentException error)
            {
                Console.Error.WriteLine(error.Message);
                WriteUsage(Console.Error);
                return 2;
            }

            try
            {
                return Run(options);
            }
            catch (ArgumentException error)
            {
                Console.Error.WriteLine(error.Message);
                return 2;
            }
        }

        /// <summary>Runs the audit and prints the report.</summary>
        /// <param name="options">The parsed options.</param>
        /// <returns>0 when the audit passed, 1 otherwise.</returns>
        private static int Run(Options options)
        {
            IReadOnlyDictionary<string, string>? headers = ReadHeaders(options.HeadersFile);
            CampaignRegistration? campaign = ReadCampaign(options.CampaignFile);
            BulkSenderProfile? profile = null;
            if (options.SpamRatePercent.HasValue)
            {
                profile = new BulkSenderProfile(options.SpamRatePercent.Value, options.Tls, options.ReverseDns);
            }

            DeliverabilityAuditOptions auditOptions = new DeliverabilityAuditOptions(options.Selectors, headers, profile, campaign);

            IDnsResolver resolver = new SystemDnsResolver(5000);
            DeliverabilityAuditResult result = DeliverabilityAudit.AuditAsync(options.Domain, auditOptions, resolver)
                .GetAwaiter()
                .GetResult();

            if (options.Json)
            {
                Console.Out.WriteLine(result.ToJson());
            }
            else
            {
                Console.Out.Write(result.ToText());
            }

            if (!result.Passed)
            {
                return 1;
            }
            if (options.FailUnderScore != null && result.Score < options.FailUnderScore)
            {
                Console.Error.WriteLine("The bulk-sender readiness score " + result.Score.ToString(CultureInfo.InvariantCulture)
                    + " is below --fail-under " + options.FailUnderScore.Value.ToString(CultureInfo.InvariantCulture) + ".");
                return 1;
            }
            return 0;
        }

        /// <summary>Parses the command line.</summary>
        /// <param name="args">The arguments.</param>
        /// <returns>The options.</returns>
        /// <exception cref="ArgumentException">An argument is unknown, repeated or missing a value.</exception>
        private static Options Parse(string[] args)
        {
            List<string> selectors = new List<string>();
            string? domain = null;
            string? headersFile = null;
            string? campaignFile = null;
            double? spamRate = null;
            int? failUnder = null;
            bool json = false;
            bool tls = false;
            bool reverseDns = false;

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--help", StringComparison.Ordinal)
                    || string.Equals(argument, "-h", StringComparison.Ordinal))
                {
                    throw new ArgumentException("--help is only valid on its own.");
                }
                if (string.Equals(argument, "--json", StringComparison.Ordinal))
                {
                    json = true;
                    continue;
                }
                if (string.Equals(argument, "--tls", StringComparison.Ordinal))
                {
                    tls = true;
                    continue;
                }
                if (string.Equals(argument, "--reverse-dns", StringComparison.Ordinal))
                {
                    reverseDns = true;
                    continue;
                }
                if (string.Equals(argument, "--selector", StringComparison.Ordinal))
                {
                    selectors.Add(Next(args, ref i, "--selector"));
                    continue;
                }
                if (string.Equals(argument, "--headers", StringComparison.Ordinal))
                {
                    headersFile = Next(args, ref i, "--headers");
                    continue;
                }
                if (string.Equals(argument, "--campaign", StringComparison.Ordinal))
                {
                    campaignFile = Next(args, ref i, "--campaign");
                    continue;
                }
                if (string.Equals(argument, "--fail-under", StringComparison.Ordinal))
                {
                    string value = Next(args, ref i, "--fail-under");
                    int parsed;
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) || parsed < 0 || parsed > 100)
                    {
                        throw new ArgumentException("--fail-under must be a number from 0 to 100.");
                    }
                    failUnder = parsed;
                    continue;
                }
                if (string.Equals(argument, "--spam-rate", StringComparison.Ordinal))
                {
                    string value = Next(args, ref i, "--spam-rate");
                    double parsed;
                    if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsed)
                        || parsed < 0 || parsed > 100)
                    {
                        throw new ArgumentException("--spam-rate must be a percentage from 0 to 100.");
                    }
                    spamRate = parsed;
                    continue;
                }
                if (argument.StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Unknown option " + argument + ".");
                }
                if (domain != null)
                {
                    throw new ArgumentException("Only one domain may be checked at a time.");
                }
                domain = argument;
            }

            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.");
            }
            if (selectors.Count == 0)
            {
                throw new ArgumentException("At least one --selector is required, for example --selector selector1.");
            }

            return new Options(domain, selectors, headersFile, campaignFile, spamRate, failUnder, json, tls, reverseDns);
        }

        /// <summary>Reads the value after an option.</summary>
        /// <param name="args">The arguments.</param>
        /// <param name="index">The option's index, advanced to the value.</param>
        /// <param name="name">The option name, for the error message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The option has no value.</exception>
        private static string Next(string[] args, ref int index, string name)
        {
            if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException(name + " needs a value.");
            }
            index++;
            return args[index];
        }

        /// <summary>Reads a JSON object of header names and values.</summary>
        /// <param name="path">The file path, or null when there is no headers file.</param>
        /// <returns>The headers, or null when the caller gave no file.</returns>
        /// <exception cref="ArgumentException">The file is missing, is not JSON, or is not an object of strings.</exception>
        private static IReadOnlyDictionary<string, string>? ReadHeaders(string? path)
        {
            if (path == null)
            {
                return null;
            }

            using JsonDocument document = ReadJson(path);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("The headers file must contain a JSON object.");
            }

            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException("Header " + property.Name + " must be a string.");
                }
                string? headerValue = property.Value.GetString();
                if (headerValue == null)
                {
                    throw new ArgumentException("Header " + property.Name + " must be a string.");
                }
                headers[property.Name] = headerValue;
            }
            return headers;
        }

        /// <summary>Reads a JSON object describing the 10DLC campaign.</summary>
        /// <param name="path">The file path, or null when there is no campaign.</param>
        /// <returns>The campaign, or null when the caller gave no file.</returns>
        /// <exception cref="ArgumentException">The file is missing, is not JSON, or lacks a required field.</exception>
        private static CampaignRegistration? ReadCampaign(string? path)
        {
            if (path == null)
            {
                return null;
            }

            using JsonDocument document = ReadJson(path);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("The campaign file must contain a JSON object.");
            }

            string brand = RequiredString(root, "brand");
            string useCase = RequiredString(root, "useCase");
            string description = RequiredString(root, "description");
            string optIn = RequiredString(root, "optInDescription");
            List<string> samples = new List<string>();
            JsonElement sampleElement;
            if (!root.TryGetProperty("sampleMessages", out sampleElement) || sampleElement.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("The campaign file needs a sampleMessages array.");
            }
            foreach (JsonElement sample in sampleElement.EnumerateArray())
            {
                if (sample.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException("Every sample message must be a string.");
                }
                string? sampleText = sample.GetString();
                if (sampleText == null)
                {
                    throw new ArgumentException("Every sample message must be a string.");
                }
                samples.Add(sampleText);
            }

            string? privacy = OptionalString(root, "privacyPolicyUrl");
            string? frequency = OptionalString(root, "frequency");
            string? dataSharing = OptionalString(root, "dataSharingStatement");

            return new CampaignRegistration(brand, useCase, description, samples, optIn, privacy, frequency, dataSharing);
        }

        /// <summary>Opens and parses a JSON file.</summary>
        /// <param name="path">The file path.</param>
        /// <returns>The parsed document.</returns>
        /// <exception cref="ArgumentException">The file is missing or is not JSON.</exception>
        private static JsonDocument ReadJson(string path)
        {
            if (!File.Exists(path))
            {
                throw new ArgumentException("The file " + path + " does not exist.");
            }

            string text = File.ReadAllText(path);
            try
            {
                JsonDocument document = JsonDocument.Parse(text);
                return document;
            }
            catch (JsonException error)
            {
                Console.Error.WriteLine("The file " + path + " is not valid JSON: " + error.Message);
                throw new ArgumentException("The file " + path + " is not valid JSON: " + error.Message, error);
            }
        }

        /// <summary>Reads an optional string property.</summary>
        /// <param name="root">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value, or null when the property is absent or null.</returns>
        /// <exception cref="ArgumentException">The property is present and is not a string.</exception>
        private static string? OptionalString(JsonElement root, string name)
        {
            JsonElement value;
            if (!root.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
            if (value.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException("The campaign " + name + " must be a string.");
            }
            return value.GetString();
        }

        /// <summary>Reads a required string property.</summary>
        /// <param name="root">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The property is missing or is not a string.</exception>
        private static string RequiredString(JsonElement root, string name)
        {
            JsonElement value;
            if (!root.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException("The campaign file needs a string " + name + ".");
            }
            string? text = value.GetString();
            if (text == null)
            {
                throw new ArgumentException("The campaign file needs a string " + name + ".");
            }
            return text;
        }

        /// <summary>Writes the usage text.</summary>
        /// <param name="writer">Where to write, standard output for help and standard error for an argument error.</param>
        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Usage: anointed-deliverability <domain> --selector <name> [options]");
            writer.WriteLine();
            writer.WriteLine("Checks SPF, DKIM, DMARC, List-Unsubscribe and RFC 8058 one-click headers,");
            writer.WriteLine("Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration.");
            writer.WriteLine();
            writer.WriteLine("Options:");
            writer.WriteLine("  --selector <name>  A DKIM selector to read. Repeat for each selector. Required.");
            writer.WriteLine("  --headers <file>   A JSON object of message headers to check for unsubscribe.");
            writer.WriteLine("  --campaign <file>  A JSON campaign profile to check for 10DLC registration.");
            writer.WriteLine("  --spam-rate <pct>  The measured spam rate percentage, which turns on the profile checks.");
            writer.WriteLine("  --tls              The sending host offers TLS.");
            writer.WriteLine("  --reverse-dns      Forward and reverse DNS agree for the sending address.");
            writer.WriteLine("  --json             Write the report as JSON.");
            writer.WriteLine("  --fail-under <n>   Exit 1 when the readiness score is below n (0 to 100).");
            writer.WriteLine("  --help, -h         Show this help.");
            writer.WriteLine();
            writer.WriteLine("Exit codes:");
            writer.WriteLine("  0  the audit passed (no error findings)");
            writer.WriteLine("  1  at least one error finding, or the score is below --fail-under");
            writer.WriteLine("  2  the arguments were invalid");
        }

        /// <summary>The parsed command line.</summary>
        private sealed class Options
        {
            internal Options(
                string domain,
                IReadOnlyList<string> selectors,
                string? headersFile,
                string? campaignFile,
                double? spamRatePercent,
                int? failUnderScore,
                bool json,
                bool tls,
                bool reverseDns)
            {
                Domain = domain;
                Selectors = selectors;
                HeadersFile = headersFile;
                CampaignFile = campaignFile;
                SpamRatePercent = spamRatePercent;
                FailUnderScore = failUnderScore;
                Json = json;
                Tls = tls;
                ReverseDns = reverseDns;
            }

            internal string Domain { get; }

            internal IReadOnlyList<string> Selectors { get; }

            internal string? HeadersFile { get; }

            internal string? CampaignFile { get; }

            internal double? SpamRatePercent { get; }

            internal int? FailUnderScore { get; }

            internal bool Json { get; }

            internal bool Tls { get; }

            internal bool ReverseDns { get; }
        }
    }
}

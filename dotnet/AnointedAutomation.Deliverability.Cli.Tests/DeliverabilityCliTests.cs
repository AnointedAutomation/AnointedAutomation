// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Cli.Tests
{
    /// <summary>Covers #844: the commands, flags, output and exit codes of the <c>anointed-deliverability</c> tool.</summary>
    public class DeliverabilityCliTests
    {

        private const string CheckArguments = "check example.org --selector s1 --sender-ip 192.0.2.10 --marketing --bulk --spam-rate 0.05";

        private const string CorrectHeaders =
            "From: sender@example.org\n" +
            "List-Unsubscribe: <https://example.org/unsubscribe>\n" +
            "List-Unsubscribe-Post: List-Unsubscribe=One-Click\n" +
            "DKIM-Signature: v=1; a=rsa-sha256; d=example.org; s=s1; h=from:list-unsubscribe:list-unsubscribe-post; bh=abc; b=def\n";
        private const string PublicKey =
            "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAnw1tXME99Hh+I4ClwH+oTU3xd0fz5s591bHDdiYfpZPBRiY3yela8jOHKJB2vI+D9SUN7cTxNy0NyVaaRl2cF0KKs42CxzI7XGYHgZ/FjXk+by8p8Tut58w8RZJu1JG9UonIkF5dqQSgBepuiE5hXRiovmiQp+ASVXAH/I6PIRyss+EHXZp1fYS7yXa2kNMnl1OPEg9QrsLqs3mpRwOi4RrOJqTINoEZouug4Lkj3jx/38eY4UOg27QmGGLC9bQa1jvkONFFvPH75h00FjdGxrOmCtELNYc6gP3mN28k20FtI13VwjDrzzV0I3C43UiqaRKc8sQifZcfJ2O4zq073QIDAQAB";

        /// <summary>Proves that repeated <c>--selector</c>, <c>--sender-ip</c> and <c>--nameserver</c> flags accumulate.</summary>
        [Fact]
        public void Parse_EachRepeatableFlag_Accumulates()
        {
            DeliverabilityCliOptions options = DeliverabilityCli.Parse(new[]
            {
                "check", "example.org", "--marketing",
                "--selector", "a", "--selector", "b",
                "--sender-ip", "192.0.2.1", "--sender-ip", "192.0.2.2",
                "--nameserver", "192.0.2.53", "--nameserver", "192.0.2.54",
            });

            Assert.Equal(2, options.Selectors.Count);
            Assert.Equal("a", options.Selectors[0]);
            Assert.Equal("b", options.Selectors[1]);
            Assert.Equal(2, options.SenderIps.Count);
            Assert.Equal(2, options.Nameservers.Count);
        }

        /// <summary>Proves that a sending address that is not an IP address is a usage error.</summary>
        [Fact]
        public async Task Run_BadSenderIp_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--marketing", "--selector", "s1", "--sender-ip", "not-an-ip" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("--sender-ip needs an IP address", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a bad numeric value for a flag is a usage error with a clear message.</summary>
        [Fact]
        public async Task Run_BadSpamRate_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--marketing", "--selector", "s1", "--spam-rate", "lots" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("--spam-rate needs a number from 0 to 100.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a bad timeout is a usage error, so no query runs with an impossible wait.</summary>
        [Fact]
        public async Task Run_BadTimeout_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--marketing", "--selector", "s1", "--timeout", "0" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("--timeout needs a whole number of milliseconds above 0.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a fully compliant domain scores 100 and exits 0.</summary>
        [Fact]
        public async Task Run_CheckCompliantFixture_Exit0()
        {
            Result result = await RunAsync(CheckArguments.Split(' '), CompliantResolver());

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Score: 100/100", result.Output, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.Error);
        }

        /// <summary>Proves that a missing DMARC record is an error finding and that the run exits 1.</summary>
        [Fact]
        public async Task Run_CheckMissingDmarc_Exit1()
        {
            FakeDnsResolver resolver = CompliantResolver();
            resolver.Set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.NxDomain, Array.Empty<string>()));

            Result result = await RunAsync(CheckArguments.Split(' '), resolver);

            Assert.Equal(1, result.ExitCode);
            Assert.Contains("dmarc.missing", result.Output, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>check</c> without a sender profile is a usage error, because the tool never picks one.</summary>
        [Fact]
        public async Task Run_CheckWithoutProfile_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--selector", "s1" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("check needs --marketing or --transactional.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>--discover-selectors</c> alone satisfies the selector requirement and reads the common selectors.</summary>
        [Fact]
        public async Task Run_DiscoverSelectors_ReadsCommonSelectors()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.org", new DnsResult(DnsStatus.Ok, new[] { "v=spf1 -all" }));
            resolver.Set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.Ok, new[] { "v=DMARC1; p=reject; rua=mailto:dmarc@example.org" }));

            Result result = await RunAsync(
                new[] { "check", "example.org", "--marketing", "--discover-selectors", "--json" },
                resolver);

            Assert.Equal(1, result.ExitCode);
            Assert.Contains("dkim.none-found", result.Output, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>--fail-under</c> above the score exits 1 even when no finding is an error.</summary>
        [Fact]
        public async Task Run_FailUnderAboveScore_Exit1()
        {
            FakeDnsResolver resolver = CompliantResolver();
            resolver.Set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.Ok, new[] { "v=DMARC1; p=none" }));

            Result result = await RunAsync((CheckArguments + " --fail-under 100").Split(' '), resolver);

            Assert.Equal(1, result.ExitCode);
            Assert.Contains("dmarc.no-rua", result.Output, StringComparison.Ordinal);
            Assert.DoesNotContain("ERROR ", result.Output, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>--fail-under</c> above 100 is a usage error with the exact message.</summary>
        [Fact]
        public async Task Run_FailUnderOutOfRange_Exit2()
        {
            Result result = await RunAsync(
                (CheckArguments + " --fail-under 101").Split(' '),
                CompliantResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("--fail-under needs a score from 0 to 100.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>headers -</c> reads the header block from standard input.</summary>
        [Fact]
        public async Task Run_HeadersFromStdin_ReadsInput()
        {
            Result result = await RunAsync(new[] { "headers", "-" }, new FakeDnsResolver(), CorrectHeaders);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("unsub.signature-not-verified", result.Output, StringComparison.Ordinal);
        }

        /// <summary>Proves that a missing header file is a usage error that names what could not be read.</summary>
        [Fact]
        public async Task Run_HeadersMissingFile_Exit2()
        {
            Result result = await RunAsync(new[] { "headers", "missing-headers.txt" }, new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("Cannot read missing-headers.txt", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that <c>--help</c> prints the usage to standard output and exits 0.</summary>
        [Fact]
        public async Task Run_Help_Exit0()
        {
            Result result = await RunAsync(new[] { "--help" }, new FakeDnsResolver());

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Usage:", result.Output, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.Error);
        }

        /// <summary>Proves that <c>--json</c> prints exactly the parity golden file, byte for byte.</summary>
        [Fact]
        public async Task Run_Json_MatchesGolden()
        {
            Result result = await RunAsync((CheckArguments + " --json").Split(' '), CompliantResolver());

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(Golden("check-compliant.json"), result.Output);
        }

        /// <summary>Proves that <c>--marketing</c> and <c>--transactional</c> together are a usage error.</summary>
        [Fact]
        public async Task Run_MarketingAndTransactional_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--transactional", "--marketing" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("--marketing and --transactional cannot be combined.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a run with no arguments is a usage error, and that it prints the usage.</summary>
        [Fact]
        public async Task Run_NoArgs_PrintsUsageExit2()
        {
            Result result = await RunAsync(Array.Empty<string>(), new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("Usage", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a run that ends normally returns no cause, so a caller can tell the two apart.</summary>
        [Fact]
        public async Task Run_Passed_ReturnsNoCause()
        {
            Result result = await RunAsync(CheckArguments.Split(' '), CompliantResolver());

            Assert.Equal(0, result.ExitCode);
            Assert.Null(result.Cause);
        }

        /// <summary>Proves that the sms command reports the vague description of the parity fixture.</summary>
        [Fact]
        public async Task Run_SmsFixture_ReportsFindings()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "parity", "cli", "sms-vague.json");

            Result result = await RunAsync(new[] { "sms", path }, new FakeDnsResolver());

            Assert.Equal(1, result.ExitCode);
            Assert.Contains("campaign.description-vague", result.Output, StringComparison.Ordinal);
        }

        /// <summary>Proves that the readable text of a compliant check is the parity golden file.</summary>
        [Fact]
        public async Task Run_TextOutput_MatchesGolden()
        {
            Result result = await RunAsync(CheckArguments.Split(' '), CompliantResolver());

            Assert.Equal(Golden("check-compliant.txt"), result.Output);
        }

        /// <summary>Proves that an unknown flag is a usage error, so a mistyped option never runs a check.</summary>
        [Fact]
        public async Task Run_UnknownFlag_Exit2()
        {
            Result result = await RunAsync(
                new[] { "check", "example.org", "--transactional", "--nope" },
                new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("Unknown option: --nope.", result.Error, StringComparison.Ordinal);
        }

        /// <summary>Proves that a usage error returns its cause to the caller, so no static state is needed to read it.</summary>
        [Fact]
        public async Task Run_UsageError_ReturnsCause()
        {
            Result result = await RunAsync(new[] { "check", "example.org" }, new FakeDnsResolver());

            Assert.Equal(2, result.ExitCode);
            Assert.Equal("check needs --marketing or --transactional.", result.Cause);
        }

        /// <summary>Proves that <c>--version</c> prints the assembly version instead of inventing one.</summary>
        [Fact]
        public async Task Run_Version_Exit0()
        {
            AssemblyInformationalVersionAttribute? attribute = typeof(DeliverabilityCli).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            Assert.NotNull(attribute);
            string expected = attribute.InformationalVersion;
            int plus = expected.IndexOf('+');
            if (plus >= 0)
            {
                expected = expected.Substring(0, plus);
            }

            Result result = await RunAsync(new[] { "--version" }, new FakeDnsResolver());

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(expected, result.Output.Trim());
        }

        private static FakeDnsResolver CompliantResolver()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.org", new DnsResult(DnsStatus.Ok, new[] { "v=spf1 ip4:192.0.2.0/24 -all" }));
            resolver.Set("TXT", "s1._domainkey.example.org", new DnsResult(DnsStatus.Ok, new[] { "v=DKIM1; k=rsa; p=" + PublicKey }));
            resolver.Set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.Ok, new[] { "v=DMARC1; p=reject; rua=mailto:dmarc@example.org" }));
            resolver.Set("PTR", "192.0.2.10", new DnsResult(DnsStatus.Ok, new[] { "mail.example.org" }));
            resolver.Set("A", "mail.example.org", new DnsResult(DnsStatus.Ok, new[] { "192.0.2.10" }));
            return resolver;
        }

        private static string Golden(string name)
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "parity", "cli", name));
        }

        private static async Task<Result> RunAsync(string[] args, FakeDnsResolver resolver, string input = "")
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            CliRunResult run = await DeliverabilityCli.RunAsync(
                args,
                new StringReader(input),
                output,
                error,
                delegate { return resolver; },
                CancellationToken.None);
            return new Result(run.ExitCode, output.ToString(), error.ToString(), run.Cause);
        }

        private sealed class Result
        {
            internal Result(int exitCode, string output, string error, string? cause)
            {
                ExitCode = exitCode;
                Output = output;
                Error = error;
                Cause = cause;
            }

            internal string? Cause { get; }

            internal string Error { get; }

            internal int ExitCode { get; }

            internal string Output { get; }
        }
    }
}

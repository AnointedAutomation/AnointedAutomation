// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { isIP } from "node:net";
import { checkDkim } from "./dkim.js";
import { checkDmarc } from "./dmarc.js";
import { DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { logError } from "./logging.js";
import { createNodeDnsResolver } from "./node-dns-resolver.js";
import { checkPtr } from "./ptr.js";
import { scoreReadiness, SenderVolume } from "./readiness.js";
import { checkSpf } from "./spf.js";
import { checkTenDlc, loadCampaignRegistration } from "./tendlc.js";
import { checkUnsubscribeHeaders, MessageKind } from "./unsubscribe.js";

/** The exit code of a check that passed. */
export const PASSED = 0;

/** The exit code of a check that failed. */
export const FAILED = 1;

/** The exit code of an invalid command line. */
export const USAGE_ERROR = 2;

/** The command a run carries out. `none` is the undetermined value and a run never dispatches it. */
export const Command = Object.freeze({
  None: "none",
  Check: "check",
  Headers: "headers",
  Sms: "sms",
});

/** The help text, the same text the .NET tool prints. */
export const USAGE = `Usage: anointed-deliverability <command> [options]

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
`;

const FIXES = new Map([
  ["campaign.age-gated", "Remove the age-gated content, or accept the manual carrier review it brings."],
  ["campaign.charity-needs-ein", "Add the charity's EIN to the registration."],
  ["campaign.description-vague", "Replace the description with a specific sentence about what the messages contain."],
  ["campaign.frequency-missing", "State how often the messages arrive, for example 2 per week."],
  ["campaign.help-missing", "Add the HELP keyword and the help response text the recipient receives."],
  ["campaign.links-not-in-samples", "Include one declared link in a sample message, as the recipient sees it."],
  ["campaign.links-undeclared", "Declare every link that appears in a sample message, or remove it."],
  ["campaign.opt-in-unproven", "Add the opt-in evidence: the text, form or URL the recipient agreed to."],
  ["campaign.opt-out-keywords", "List the opt-out keywords the campaign accepts, including STOP."],
  ["campaign.privacy-missing", "Add the privacy policy URL the opt-in shows."],
  ["campaign.privacy-no-sms-statement", "Add a sentence to the privacy policy that says the number is not sold or shared for SMS marketing."],
  ["campaign.privacy-text-not-supplied", "Supply the privacy policy text so it can be reviewed with the registration."],
  ["campaign.prohibited-content", "Remove sex, hate, alcohol, firearms or tobacco content, which carriers do not allow."],
  ["campaign.public-shortener", "Replace the public URL shortener link with a branded link on your own domain."],
  ["campaign.sample-missing-brand", "Name the brand in every sample message, so the recipient knows who is texting."],
  ["campaign.sample-missing-opt-out", "Add reply STOP to every sample message."],
  ["campaign.sample-use-case-mismatch", "Make the samples match the registered use case, or change the use case."],
  ["campaign.samples-too-few", "Add sample messages until the registration has between 2 and 5."],
  ["campaign.samples-too-many", "Cut the sample messages down to at most 5."],
  ["campaign.terms-missing", "Add the terms URL the opt-in shows."],
  ["campaign.url-not-https", "Change every http link to https."],
  ["campaign.use-case-missing", "Add the registered use case, for example Marketing or Account Notifications."],
  ["dkim.cname-chain-too-long", "Point the selector name at the DKIM key with one CNAME, or publish the key record directly."],
  ["dkim.dns-error", "Check that the selector name answers, then run the check again."],
  ["dkim.key-revoked", "Publish the new public key in p=, or remove the selector from your signing setup."],
  ["dkim.key-short", "Generate a 2048-bit RSA key and publish its public key."],
  ["dkim.key-too-short", "Generate a 2048-bit RSA key and publish its public key."],
  ["dkim.key-type", "Use an rsa or ed25519 key in the k= tag."],
  ["dkim.none-found", "Publish the DKIM public key for the selector you sign with, or sign mail with DKIM."],
  ["dkim.selector-missing", "Publish the DKIM public key at the selector name, or pass the selector your mail is signed with."],
  ["dkim.sha1-only", "Sign with rsa-sha256, because rsa-sha1 is deprecated."],
  ["dkim.syntax", "Replace the record with a DKIM key record that has a v=DKIM1 tag and a p= public key."],
  ["dkim.test-mode", "Remove t=y once the key is in production."],
  ["dmarc.alignment-invalid", "Set adkim and aspf to r or s."],
  ["dmarc.dns-error", "Check that _dmarc answers, then run the check again."],
  ["dmarc.missing", "Publish one v=DMARC1 TXT record at _dmarc with a p= policy and a rua= address."],
  ["dmarc.multiple-records", "Keep one v=DMARC1 TXT record at _dmarc."],
  ["dmarc.no-rua", "Add a rua=mailto: address that accepts aggregate reports."],
  ["dmarc.pct-partial", "Raise pct= to 100 once the reports show no failure."],
  ["dmarc.policy-invalid", "Set p= to none, quarantine or reject."],
  ["dmarc.policy-none", "Move the policy to p=quarantine, then to p=reject once the reports are clean."],
  ["dmarc.report-uri-scheme", "Use a mailto: or https: report address."],
  ["dmarc.report-uri-unauthorized", "Point rua= at a host that authorizes the domain in its DMARC record."],
  ["dmarc.subdomain-weaker", "Set sp= to the same policy as p=, or remove sp= so p= applies."],
  ["dmarc.syntax", "Remove or correct the tag the message names, then check the record again."],
  ["ptr.missing", "Ask your host to set a PTR record for the sending address."],
  ["ptr.not-forward-confirmed", "Make the PTR name resolve back to the sending address."],
  ["readiness.not-assessed", "Supply the input the requirement needs, so it is checked instead of skipped."],
  ["readiness.requirement-failed", "Fix the requirement named in the finding, then run the check again."],
  ["spf.all-neutral", "End the record with -all or ~all so receivers get a verdict."],
  ["spf.all-pass", "End the record with -all so unlisted hosts are not authorized."],
  ["spf.all-softfail", "Keep ~all only while you test, then move to -all."],
  ["spf.dns-error", "Check that the name answers, then run the check again."],
  ["spf.include-loop", "Break the loop by giving one domain a record that does not include the other."],
  ["spf.include-missing", "Publish an SPF record at the include target, or remove the include term."],
  ["spf.lookup-traversal-capped", "Flatten the includes so the whole tree can be checked."],
  ["spf.macros-not-evaluated", "Replace the macro with the literal hosts it expands to."],
  ["spf.missing", "Publish one v=spf1 TXT record that lists the hosts you send from and ends with -all."],
  ["spf.multiple-records", "Merge the SPF records into one v=spf1 record at the domain."],
  ["spf.no-all", "End the record with -all, or add a redirect term."],
  ["spf.ptr-used", "Replace the ptr term with ip4 or include terms, because reverse DNS is unreliable."],
  ["spf.ranges-truncated", "Flatten fewer includes so the authorized ranges stay under 500 entries."],
  ["spf.record-large", "Shorten the record by flattening includes into ip4 and ip6 terms."],
  ["spf.redirect-ignored", "Remove the redirect term or the all term, because a redirect after all is never used."],
  ["spf.syntax", "Remove or correct the token the message names, then check the record with an SPF tester."],
  ["spf.too-many-lookups", "Flatten the includes into ip4 and ip6 terms so the record needs at most 10 lookups."],
  ["spf.too-many-mx-hosts", "Replace the mx term with explicit ip4 or ip6 terms for the hosts that send mail."],
  ["spf.too-many-void-lookups", "Remove the include or a terms that point at names with no record."],
  ["unsub.duplicate-header", "Keep one List-Unsubscribe header."],
  ["unsub.http-uri", "Change the http URI to https."],
  ["unsub.missing", "Add a List-Unsubscribe header with an https URI."],
  ["unsub.multiple-https", "Keep one https URI."],
  ["unsub.no-dkim-signature", "Sign the message with DKIM."],
  ["unsub.no-https", "Use an https URI in List-Unsubscribe."],
  ["unsub.no-post-header", "Add List-Unsubscribe-Post: List-Unsubscribe=One-Click."],
  ["unsub.not-signed", "Add list-unsubscribe and list-unsubscribe-post to the DKIM-Signature h= tag."],
  ["unsub.post-value", "Set the value to exactly List-Unsubscribe=One-Click."],
  ["unsub.signature-not-verified", "Verify the signature with your mail provider before you send."],
  ["unsub.syntax", "Write the header as comma separated <URI> entries."],
]);

const DEFAULT_FIX = "Follow the linked document and run the check again.";

const START_SCORE = 100;
const ERROR_PENALTY = 20;
const WARNING_PENALTY = 5;

/** The per-query timeout the .NET tool recommends when the caller gives none. */
const DEFAULT_TIMEOUT_MS = 5000;

/** The retry count and concurrency the tool shares with the .NET `DnsResolverOptions.Recommended`. */
const RESOLVER_TRIES = 1;

/**
 * An invalid command line: the message is the line the .NET tool prints, and the run also prints the usage.
 */
class UsageError extends Error {}

/**
 * A file the run could not read, already worded the way the .NET tool words it.
 */
class ReadError extends Error {}

/**
 * Runs the `anointed-deliverability` command over one DNS resolver and prints the findings as readable text or JSON,
 * the same commands, flags, output and exit codes as the .NET `DeliverabilityCli`. Kept out of `cli.js` so a test can
 * pass a fake resolver, a standard input string and captured writers.
 *
 * @param {string[]} argv The command line, without the executable name.
 * @param {{stdout: Function, stderr: Function, stdin?: string|Function, resolver?: object|Function}} io Where the run
 *   writes and reads: `stdout` and `stderr` are required and take one string, `stdin` is the text for `headers -` (or a
 *   function that returns it), and `resolver` is the resolver a `check` run uses, or a function that builds it from the
 *   parsed `--nameserver` and `--timeout` values. A test passes a fake.
 * @returns {Promise<number>} The exit code: 0 passed, 1 failed, 2 invalid arguments.
 * @throws {TypeError} The command line is not an array of strings, io is not an object, or a writer is missing.
 */
export async function run(argv, io) {
  if (!Array.isArray(argv)) {
    throw new TypeError("run takes the command line as an array of strings.");
  }
  if (io === null || typeof io !== "object" || Array.isArray(io)) {
    throw new TypeError("run takes an io object with stdout and stderr writers.");
  }

  const stdout = writerOf(io.stdout, "stdout");
  const stderr = writerOf(io.stderr, "stderr");

  const options = parseCommandLine(argv, stderr);
  if (options === null) {
    return USAGE_ERROR;
  }

  if (options.help) {
    stdout(USAGE);
    return PASSED;
  }
  if (options.version) {
    return printVersion(stdout, stderr);
  }

  let report;
  try {
    report = await reportOf(options, io);
  } catch (error) {
    logError("The check could not produce a report, so the run stops.", error);
    return handleFailure(error, stderr);
  }

  return finishWithReport(options, report, stdout);
}

/**
 * Runs the command the parsed command line names and returns its report.
 *
 * @param {object} options The parsed command line.
 * @param {object} io Where the run reads.
 * @returns {Promise<DeliverabilityReport>} The report.
 */
async function reportOf(options, io) {
  if (options.command === Command.Check) {
    return runCheck(options, io);
  }
  if (options.command === Command.Headers) {
    return runHeaders(options, io);
  }
  return runSms(options);
}

/**
 * Runs every check the `check` command needs and merges the findings into one report.
 *
 * @param {object} options The parsed command line.
 * @param {object} io The resolver, or a function that builds it.
 * @returns {Promise<DeliverabilityReport>} The merged report.
 */
async function runCheck(options, io) {
  const resolver = resolverOf(options, io);

  const spf = await checkSpf(options.target, resolver);
  const dkim = await checkDkim(
    options.target,
    options.selectors,
    { discoverCommonSelectors: options.discoverSelectors },
    resolver,
  );

  // The tool has no public suffix list, so the domain is its own organizational domain. A guessed boundary is wrong
  // for suffixes such as co.uk, and DMARC reads the domain's own record either way.
  const dmarc = await checkDmarc(options.target, options.target, resolver);

  let ptr = null;
  if (options.senderIps.length > 0) {
    for (const address of options.senderIps) {
      if (isIP(address) === 0) {
        throw new UsageError(`--sender-ip needs an IP address: ${address} is not one.`);
      }
    }
    ptr = await checkPtr(options.senderIps, resolver);
  }

  const readiness = scoreReadiness(
    { spf, dkim, dmarc, unsubscribe: null, ptr },
    {
      volume: options.bulk ? SenderVolume.Bulk : SenderVolume.NonBulk,
      kind: options.profile,
      spamRatePercent: options.spamRatePercent,
    },
  );

  const report = new DeliverabilityReport();
  report.addRange(spf.findings).addRange(dkim.findings).addRange(dmarc.findings);
  if (ptr !== null) {
    report.addRange(ptr.findings);
  }
  report.addRange(readiness.findings);
  return report;
}

/**
 * Reads the header block and checks it.
 *
 * @param {object} options The parsed command line.
 * @param {object} io Standard input, read when the target is `-`.
 * @returns {Promise<DeliverabilityReport>} The report of the header check.
 */
async function runHeaders(options, io) {
  let block;
  if (options.target === "-") {
    if (typeof io.stdin === "function") {
      block = await io.stdin();
    } else if (typeof io.stdin === "string") {
      block = io.stdin;
    } else {
      throw new TypeError("The headers - command needs standard input.");
    }
  } else {
    block = readText(options.target);
  }

  const kind = options.profileGiven ? options.profile : MessageKind.Marketing;
  const result = checkUnsubscribeHeaders(block, kind);
  const report = new DeliverabilityReport();
  report.addRange(result.findings);
  return report;
}

/**
 * Reads a campaign registration and checks it.
 *
 * @param {object} options The parsed command line.
 * @returns {DeliverabilityReport} The report of the preflight.
 */
function runSms(options) {
  const json = readText(options.target);

  // The .NET reader reports invalid JSON with the file name in front, and a registration that parses but breaks a
  // rule with the rule message alone, so the two are told apart here.
  try {
    JSON.parse(json);
  } catch (error) {
    logError(`The campaign registration file ${options.target} is not valid JSON, so the run stops.`, error);
    throw new ReadError(`Cannot read ${options.target}: ${error.message}`);
  }

  const registration = loadCampaignRegistration(json);
  const result = checkTenDlc(registration);
  const report = new DeliverabilityReport();
  report.addRange(result.findings);
  return report;
}

/**
 * Reads a file as UTF-8 text, naming it the way the .NET tool names it when it cannot be read.
 *
 * @param {string} path The file.
 * @returns {string} The text.
 */
function readText(path) {
  try {
    return readFileSync(path, "utf8");
  } catch (error) {
    logError(`The file ${path} could not be read, so the run stops.`, error);
    throw new ReadError(`Cannot read ${path}: ${error.message}`);
  }
}

/**
 * Builds the resolver a `check` run uses: the one the caller passed, or the default resolver over `node:dns/promises`
 * with the parsed name servers and timeout.
 *
 * @param {object} options The parsed command line.
 * @param {object} io The injected resolver, or a function that builds it.
 * @returns {object} The resolver.
 */
function resolverOf(options, io) {
  if (typeof io.resolver === "function") {
    return io.resolver(options);
  }
  if (io.resolver !== null && typeof io.resolver === "object") {
    return io.resolver;
  }

  let servers = "system";
  if (options.nameservers.length > 0) {
    for (const address of options.nameservers) {
      if (isIP(address) === 0) {
        throw new UsageError(`--nameserver needs an IP address: ${address} is not one.`);
      }
    }
    servers = options.nameservers;
  }

  return createNodeDnsResolver({
    servers,
    timeoutMs: options.timeoutMs === null ? DEFAULT_TIMEOUT_MS : options.timeoutMs,
    tries: RESOLVER_TRIES,
  });
}

/**
 * Parses the command line, or reports a usage error.
 *
 * @param {string[]} argv The command line.
 * @param {Function} stderr The error writer.
 * @returns {object|null} The parsed options, or null on a usage error.
 */
function parseCommandLine(argv, stderr) {
  try {
    return parse(argv);
  } catch (error) {
    logError("The command line arguments could not be read, so the run stops.", error);
    if (!(error instanceof UsageError)) {
      throw error;
    }
    failWithUsage(stderr, error.message);
    return null;
  }
}

/**
 * Parses the command line. Every value has meaning: `profile` is marketing or transactional and is never chosen by the
 * tool, and a null `spamRatePercent` or `timeoutMs` means the caller did not give them, not a hidden default.
 *
 * @param {string[]} args The command line, without the executable name.
 * @returns {object} The parsed options.
 * @throws {UsageError} A command or value is missing, unknown, repeated where it cannot be, or out of range.
 */
export function parse(args) {
  const options = {
    command: Command.None,
    target: null,
    selectors: [],
    discoverSelectors: false,
    senderIps: [],
    profile: MessageKind.None,
    profileGiven: false,
    bulk: false,
    spamRatePercent: null,
    nameservers: [],
    timeoutMs: null,
    json: false,
    failUnder: null,
    help: false,
    version: false,
  };

  let index = 0;
  while (index < args.length) {
    index = applyArgument(options, args, index);
  }

  if (options.help || options.version) {
    return options;
  }
  validateParsedOptions(options);
  return options;
}

/**
 * Sets the command, rejecting a second one.
 *
 * @param {object} options The parsed options.
 * @param {string} command The command.
 * @param {string} argument The argument that named it.
 * @returns {void}
 * @throws {UsageError} A command was already given.
 */
function setCommand(options, command, argument) {
  if (options.command !== Command.None) {
    throw new UsageError(`Only one command can be given: ${argument} is a second one.`);
  }
  options.command = command;
}

/**
 * Sets the target, rejecting a second one.
 *
 * @param {object} options The parsed options.
 * @param {string} target The domain, file or `-`.
 * @returns {void}
 * @throws {UsageError} A target was already given.
 */
function setTarget(options, target) {
  if (options.target !== null) {
    throw new UsageError("Only one target can be given at a time.");
  }
  options.target = target;
}

/**
 * Sets the sender profile, rejecting the other one.
 *
 * @param {object} options The parsed options.
 * @param {string} profile Marketing or transactional.
 * @param {string} argument The option that named it.
 * @returns {void}
 * @throws {UsageError} A profile was already given.
 */
function setProfile(options, profile, argument) {
  if (options.profileGiven && options.profile !== profile) {
    throw new UsageError("--marketing and --transactional cannot be combined.");
  }
  options.profile = profile;
  options.profileGiven = true;
}

/**
 * Applies one command line argument and returns the next index to read.
 *
 * @param {object} options The parsed options.
 * @param {string[]} args The command line.
 * @param {number} index The argument's index.
 * @returns {number} The next index to read.
 * @throws {UsageError} An argument is unknown, repeated or missing its value.
 */
function applyArgument(options, args, index) {
  const argument = args[index];
  const handler = ARGUMENT_HANDLERS.get(argument);
  if (handler !== undefined) {
    return handler(options, args, index);
  }
  if (argument.startsWith("-")) {
    if (argument === "-") {
      setTarget(options, argument);
      return index + 1;
    }
    throw new UsageError(`Unknown option: ${argument}.`);
  }
  setTarget(options, argument);
  return index + 1;
}

/**
 * Checks the parsed options and applies the defaults that depend on them.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 * @throws {UsageError} A required value is missing or an option is used in the wrong command.
 */
function validateParsedOptions(options) {
  validateCommandAndTarget(options);
  validateCheckOnlyOptions(options);
  validateCheckCommand(options);
  validateStdin(options);
  applyHeadersDefault(options);
}

/**
 * Validates that the command and target are present and valid for that command.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 * @throws {UsageError} A command is missing or a required target is absent.
 */
function validateCommandAndTarget(options) {
  if (options.command === Command.None) {
    throw new UsageError("A command is required.");
  }
  if (options.target !== null) {
    return;
  }
  if (options.command === Command.Check) {
    throw new UsageError("A domain is required.");
  }
  if (options.command === Command.Headers) {
    throw new UsageError("A header file or - is required.");
  }
  throw new UsageError("A registration file is required.");
}

/**
 * Tells whether any option is restricted to the check command.
 *
 * @param {object} options The parsed options.
 * @returns {boolean} True when a check-only option is set.
 */
function isCheckOnly(options) {
  return options.selectors.length > 0
    || options.discoverSelectors
    || options.senderIps.length > 0
    || options.bulk
    || options.spamRatePercent !== null
    || options.failUnder !== null;
}

/**
 * Validates that check-only options are used with check and that profiles are not set for sms.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 * @throws {UsageError} An option is used in a command that does not allow it.
 */
function validateCheckOnlyOptions(options) {
  if (options.command !== Command.Check && isCheckOnly(options)) {
    throw new UsageError("The DKIM, sender, bulk, --spam-rate and --fail-under options apply only to check.");
  }
  if (options.command === Command.Sms && options.profileGiven) {
    throw new UsageError("--marketing and --transactional apply only to check and headers.");
  }
}

/**
 * Validates the options that only the check command accepts.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 * @throws {UsageError} check is missing a profile or a selector source.
 */
function validateCheckCommand(options) {
  if (options.command !== Command.Check) {
    return;
  }
  if (!options.profileGiven) {
    throw new UsageError("check needs --marketing or --transactional.");
  }
  if (options.selectors.length === 0 && !options.discoverSelectors) {
    throw new UsageError("check needs --selector or --discover-selectors.");
  }
}

/**
 * Validates that standard input is read only by the headers command.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 * @throws {UsageError} - is used outside the headers command.
 */
function validateStdin(options) {
  if (options.target === "-" && options.command !== Command.Headers) {
    throw new UsageError("- reads standard input for headers only.");
  }
}

/**
 * Applies the default profile used by the headers command.
 *
 * @param {object} options The parsed options.
 * @returns {void}
 */
function applyHeadersDefault(options) {
  if (options.command === Command.Headers && options.profile === MessageKind.None) {
    options.profile = MessageKind.Marketing;
  }
}

const ARGUMENT_HANDLERS = new Map([
  ["-h", (options, args, index) => { options.help = true; return index + 1; }],
  ["--help", (options, args, index) => { options.help = true; return index + 1; }],
  ["--version", (options, args, index) => { options.version = true; return index + 1; }],
  ["check", (options, args, index) => { setCommand(options, Command.Check, args[index]); return index + 1; }],
  ["headers", (options, args, index) => { setCommand(options, Command.Headers, args[index]); return index + 1; }],
  ["sms", (options, args, index) => { setCommand(options, Command.Sms, args[index]); return index + 1; }],
  ["--selector", (options, args, index) => { options.selectors.push(next(args, index, args[index])); return index + 2; }],
  ["--discover-selectors", (options, args, index) => { options.discoverSelectors = true; return index + 1; }],
  ["--sender-ip", (options, args, index) => { options.senderIps.push(next(args, index, args[index])); return index + 2; }],
  ["--marketing", (options, args, index) => { setProfile(options, MessageKind.Marketing, args[index]); return index + 1; }],
  ["--transactional", (options, args, index) => { setProfile(options, MessageKind.Transactional, args[index]); return index + 1; }],
  ["--bulk", (options, args, index) => { options.bulk = true; return index + 1; }],
  ["--spam-rate", (options, args, index) => { options.spamRatePercent = parseSpamRate(next(args, index, args[index])); return index + 2; }],
  ["--nameserver", (options, args, index) => { options.nameservers.push(next(args, index, args[index])); return index + 2; }],
  ["--timeout", (options, args, index) => { options.timeoutMs = parseTimeout(next(args, index, args[index])); return index + 2; }],
  ["--json", (options, args, index) => { options.json = true; return index + 1; }],
  ["--fail-under", (options, args, index) => { options.failUnder = parseScore(next(args, index, args[index])); return index + 2; }],
]);

/**
 * Reads the value of an option.
 *
 * @param {string[]} args The command line.
 * @param {number} index The option's index.
 * @param {string} option The option name, for the message.
 * @returns {string} The value.
 * @throws {UsageError} The option has no value.
 */
function next(args, index, option) {
  if (index + 1 >= args.length) {
    throw new UsageError(`${option} needs a value.`);
  }
  return args[index + 1];
}

/**
 * Reads `--fail-under`.
 *
 * @param {string} value The value.
 * @returns {number} The score.
 * @throws {UsageError} The value is not a whole number from 0 to 100.
 */
function parseScore(value) {
  const score = wholeNumber(value);
  if (score === null || score < 0 || score > 100) {
    throw new UsageError("--fail-under needs a score from 0 to 100.");
  }
  return score;
}

/**
 * Reads `--spam-rate`.
 *
 * @param {string} value The value.
 * @returns {string} The rate in percent, as the caller wrote it.
 * @throws {UsageError} The value is not a number from 0 to 100.
 */
function parseSpamRate(value) {
  const text = value.trim();
  const accepted = /^[+-]?(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?$/.test(text);
  const rate = accepted ? Number(text.replaceAll(",", "")) : Number.NaN;
  if (!Number.isFinite(rate) || rate < 0 || rate > 100) {
    throw new UsageError("--spam-rate needs a number from 0 to 100.");
  }
  return text;
}

/**
 * Reads `--timeout`.
 *
 * @param {string} value The value.
 * @returns {number} The timeout in milliseconds.
 * @throws {UsageError} The value is not a whole number above zero.
 */
function parseTimeout(value) {
  const timeout = wholeNumber(value);
  if (timeout === null || timeout <= 0) {
    throw new UsageError("--timeout needs a whole number of milliseconds above 0.");
  }
  return timeout;
}

/**
 * Reads a whole number, the way `int.TryParse` with the invariant culture does.
 *
 * @param {string} value The text.
 * @returns {number|null} The number, or null when the text is not a whole number.
 */
function wholeNumber(value) {
  const text = value.trim();
  if (!/^[+-]?\d+$/.test(text)) {
    return null;
  }
  const number = Number(text);
  return Number.isSafeInteger(number) ? number : null;
}

/**
 * Turns the counts into the 0 to 100 score the tool prints: 100 points, less 20 per error and 5 per warning, never
 * below zero. An info finding changes nothing, because it is worth knowing and not a problem.
 *
 * @param {number} errorCount Number of error findings.
 * @param {number} warningCount Number of warning findings.
 * @returns {number} The score from 0 to 100.
 */
export function scoreOf(errorCount, warningCount) {
  const score = START_SCORE - (errorCount * ERROR_PENALTY) - (warningCount * WARNING_PENALTY);
  return score < 0 ? 0 : score;
}

/**
 * Renders the report and tells whether the run passed.
 *
 * @param {object} options The parsed command line.
 * @param {DeliverabilityReport} report The report.
 * @param {Function} stdout The output writer.
 * @returns {number} The exit code.
 */
function finishWithReport(options, report, stdout) {
  const severity = scoreCounts(report);
  const score = options.command === Command.Check ? scoreOf(severity.errorCount, severity.warningCount) : null;
  if (options.json) {
    // One final line feed on every platform, so the report reads the same way everywhere.
    stdout(`${renderJson(options, score, report)}\n`);
  } else {
    stdout(renderText(options, score, report.findings));
  }
  return isPassed(options, score, severity) ? PASSED : FAILED;
}

/**
 * Tells whether the run passed.
 *
 * @param {object} options The parsed command line.
 * @param {number|null} score The score for a check run.
 * @param {{errorCount: number}} severity The severity counts.
 * @returns {boolean} True when the run passed.
 */
function isPassed(options, score, severity) {
  if (severity.errorCount !== 0) {
    return false;
  }
  if (options.command === Command.Check && options.failUnder !== null && score < options.failUnder) {
    return false;
  }
  return true;
}

/**
 * Counts the report by severity.
 *
 * @param {DeliverabilityReport} report The report.
 * @returns {{errorCount: number, warningCount: number, infoCount: number}} The counts.
 */
function scoreCounts(report) {
  return {
    errorCount: report.errorCount,
    warningCount: report.warningCount,
    infoCount: report.infoCount,
  };
}

/**
 * Writes the readable report.
 *
 * @param {object} options The parsed command line.
 * @param {number|null} score The score for a `check` run, or null for the headers and sms commands.
 * @param {readonly object[]} findings The findings, already sorted.
 * @returns {string} The text, ending in one newline.
 */
export function renderText(options, score, findings) {
  let text = "";
  if (score !== null) {
    text += `Sender profile: bulk=${options.bulk ? "true" : "false"}, ${
      options.profile === MessageKind.Transactional ? "transactional" : "marketing"
    }\n`;
    text += `Score: ${score}/100\n`;
  }

  if (findings.length > 0 && score !== null) {
    text += "\n";
  }
  for (let index = 0; index < findings.length; index++) {
    const finding = findings[index];
    text += `${severityText(finding.severity)} ${finding.code}: ${finding.message}\n`;
    text += ` Fix: ${fixOf(finding.code)}\n`;
    text += ` See: ${finding.docUrl}\n`;
    if (index + 1 < findings.length) {
      text += "\n";
    }
  }
  return text;
}

/**
 * Writes the JSON report, two-space indented with `\n` line endings, the shape the .NET tool writes.
 *
 * @param {object} options The parsed command line.
 * @param {number|null} score The score for a `check` run, or null for the headers and sms commands.
 * @param {DeliverabilityReport} report The report.
 * @returns {string} The JSON text, without a final newline.
 */
export function renderJson(options, score, report) {
  const body = {
    command: options.command,
    target: options.target,
  };
  if (score !== null) {
    body.score = score;
  }
  body.passed = report.errorCount === 0;
  body.errorCount = report.errorCount;
  body.warningCount = report.warningCount;
  body.infoCount = report.infoCount;
  body.findings = report.findings.map((finding) => ({
    code: finding.code,
    severity: finding.severity,
    message: finding.message,
    evidence: finding.evidence,
    docUrl: finding.docUrl,
  }));
  return JSON.stringify(body, null, 2);
}

/**
 * Gives the one sentence fix for a finding code.
 *
 * @param {string} code The finding code.
 * @returns {string} The fix sentence.
 */
export function fixOf(code) {
  return FIXES.get(code) ?? DEFAULT_FIX;
}

/**
 * Gives the upper-case severity of the text output.
 *
 * @param {string} severity The severity.
 * @returns {string} ERROR, WARNING or INFO.
 */
function severityText(severity) {
  if (severity === DeliverabilitySeverity.Error) {
    return "ERROR";
  }
  if (severity === DeliverabilitySeverity.Warning) {
    return "WARNING";
  }
  return "INFO";
}

/**
 * Prints the tool version, or reports a failure when the manifest cannot be read.
 *
 * @param {Function} stdout The output writer.
 * @param {Function} stderr The error writer.
 * @returns {Promise<number>} The exit code.
 */
async function printVersion(stdout, stderr) {
  let text;
  try {
    text = version();
  } catch (error) {
    logError("The package version could not be read, so the run stops with exit code 1.", error);
    fail(stderr, error.message);
    return FAILED;
  }
  stdout(`${text}\n`);
  return PASSED;
}

/**
 * Gives the tool version, read from the package manifest.
 *
 * @returns {string} The version, without build metadata.
 * @throws {Error} The manifest carries no version, so no version is invented.
 */
function version() {
  const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));
  if (typeof manifest.version !== "string" || manifest.version.trim() === "") {
    throw new Error("The package manifest carries no version, so --version has no value to print.");
  }
  const plus = manifest.version.indexOf("+");
  return plus < 0 ? manifest.version : manifest.version.slice(0, plus);
}

/**
 * Checks that the caller supplied a writer, so no output is ever written to a stream the caller did not name.
 *
 * @param {unknown} injected The writer the caller passed.
 * @param {string} name The io field the writer belongs to, for the message.
 * @returns {Function} The writer.
 * @throws {TypeError} The writer is missing or is not a function.
 */
function writerOf(injected, name) {
  if (typeof injected !== "function") {
    throw new TypeError(`run needs a ${name} writer function.`);
  }
  return injected;
}

/**
 * Reports a failure the way the .NET tool reports it and gives the exit code.
 *
 * @param {Error} error The failure.
 * @param {Function} stderr The error writer.
 * @returns {number} The exit code.
 */
function handleFailure(error, stderr) {
  if (error instanceof ReadError) {
    fail(stderr, error.message);
    return USAGE_ERROR;
  }
  if (error instanceof UsageError) {
    failWithUsage(stderr, error.message);
    return USAGE_ERROR;
  }

  // A machine with no system DNS server or a broken resolver lands here; the caller can pass --nameserver instead.
  fail(stderr, error.message);
  return USAGE_ERROR;
}

/**
 * Writes the warning line the .NET tool logs before it prints the message for the user.
 *
 * @param {Function} stderr The error writer.
 * @param {string} message The message.
 * @returns {void}
 */
function fail(stderr, message) {
  stderr(`warning: ${message}\n`);
  stderr(`${message}\n`);
}

/**
 * Writes the message, a blank line and the usage.
 *
 * @param {Function} stderr The error writer.
 * @param {string} message The message.
 * @returns {void}
 */
function failWithUsage(stderr, message) {
  fail(stderr, message);
  stderr("\n");
  stderr(USAGE);
}

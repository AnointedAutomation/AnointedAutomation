// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync, statSync } from "node:fs";
import { auditPages, auditSite } from "./audit.js";
import { createGuardedFetch, resolveWithDns, withUserAgent } from "./host-guard.js";
import { logError, logWarning } from "./log.js";
import { auditRepository } from "./repository.js";
import { PACKAGE_VERSION } from "./version.js";

/** Exit codes of the anointed-seo command. */
export const CLI_EXIT = Object.freeze({
  Passed: 0,
  Failed: 1,
  Usage: 2,
});

/** The command's help text. */
export const CLI_USAGE = `anointed-seo audits a local repository's own code, or one URL for agent and search readiness.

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
  --user-agent <value> User-Agent to send with each request. URL audits only. Default
                       anointed-seo/<version> (+https://github.com/AnointedAutomation/AnointedAutomation).
  --quiet              Print nothing; the exit code carries the answer.
  -h, --help           Show this help.
  --version            Show the tool version.

Exit codes:
  0  the audit passed (no errors and the score met --fail-under)
  1  the audit failed
  2  the arguments were invalid

`;

const FLAG_HANDLERS = {
  "-h": (options) => { options.help = true; },
  "--help": (options) => { options.help = true; },
  "--version": (options) => { options.version = true; },
  "--json": (options) => { options.json = true; },
  "--quiet": (options) => { options.quiet = true; },
  "--no-markdown": (options) => { options.checkMarkdown = false; },
  "--no-links": (options) => { options.checkLinks = false; },
  "--pages": (options) => { options.pages = true; },
  "--allow-private-hosts": (options) => { options.allowPrivateHosts = true; },
};

const VALUE_HANDLERS = {
  "--max-urls": (options, value) => { options.maxUrls = parseMaxUrls(value); },
  "--page-url": (options, value) => { options.pageUrls.push(parsePageUrl(value)); },
  "--url-file": (options, value) => { options.urlFile = parseUrlFile(value); },
  "--max-pages": (options, value) => { options.maxPages = parseMaxPages(value); },
  "--concurrency": (options, value) => { options.concurrency = parseConcurrency(value); },
  "--user-agent": (options, value) => { options.userAgent = parseUserAgent(value); },
  "--fail-under": (options, value) => { options.failUnder = parseScore(value); },
  "--timeout": (options, value) => { options.timeoutMs = parseTimeout(value); },
};

/**
 * Parses the command line.
 *
 * @param {string[]} argv Arguments after the executable name.
 * @returns {{target: string|null, json: boolean, quiet: boolean, checkMarkdown: boolean, checkLinks: boolean, maxUrls: number, concurrency: number, allowPrivateHosts: boolean, userAgent: string|null, failUnder: number|null, timeoutMs: number, help: boolean, version: boolean}}
 */
export function parseCliArgs(argv) {
  const options = {
    target: null,
    json: false,
    quiet: false,
    checkMarkdown: true,
    checkLinks: true,
    maxUrls: 50,
    concurrency: 4,
    pages: false,
    pageUrls: [],
    urlFile: null,
    maxPages: 25,
    allowPrivateHosts: false,
    userAgent: null,
    failUnder: null,
    timeoutMs: 30000,
    help: false,
    version: false,
  };
  const args = [...(argv || [])];
  if (args[0] === "audit") {
    args.shift();
  }
  for (let i = 0; i < args.length; i += 1) {
    const argument = args[i];
    if (Object.hasOwn(FLAG_HANDLERS, argument)) {
      FLAG_HANDLERS[argument](options);
    } else if (Object.hasOwn(VALUE_HANDLERS, argument)) {
      VALUE_HANDLERS[argument](options, nextValue(args, i, argument));
      i += 1;
    } else {
      applyTarget(options, argument);
    }
  }
  if (options.pages && (options.pageUrls.length > 0 || options.urlFile !== null)) {
    throw new TypeError("--pages cannot be combined with --page-url or --url-file.");
  }
  return options;
}

function applyTarget(options, argument) {
  if (argument.startsWith("-")) {
    throw new TypeError(`Unknown option: ${argument}.`);
  }
  if (options.target !== null) {
    throw new TypeError("Only one directory or URL can be audited at a time.");
  }
  options.target = argument;
}

/**
 * Runs the command, writing the report to stdout and problems to stderr.
 *
 * @param {string[]} argv Arguments after the executable name.
 * @param {{stdout?: {write: Function}, stderr?: {write: Function}, fetch?: typeof fetch, resolveHost?: (host: string) => Promise<string[]|null>}} [io]
 * @returns {Promise<number>} The process exit code.
 */
export async function runSeoCli(argv, io = {}) {
  const stdout = io.stdout ?? process.stdout;
  const stderr = io.stderr ?? process.stderr;

  const invocation = parseInvocation(argv, stdout, stderr);
  if (invocation.exitCode !== undefined) {
    return invocation.exitCode;
  }
  const { options } = invocation;
  const pageMode = isPageMode(options);

  const target = await runTargetAudit(options, pageMode, io, stderr);
  if (target.exitCode !== undefined) {
    return target.exitCode;
  }
  const result = target.result;
  writeResult(stdout, options, result);
  return isPassing(result, options, pageMode) ? CLI_EXIT.Passed : CLI_EXIT.Failed;
}

function isPageMode(options) {
  return options.pages || options.pageUrls.length > 0 || options.urlFile !== null;
}

function writeResult(stdout, options, result) {
  if (options.quiet) {
    return;
  }
  stdout.write(options.json ? `${result.toJson()}\n` : result.toText());
}

function parseInvocation(argv, stdout, stderr) {
  let options;
  try {
    options = parseCliArgs(argv);
  } catch (error) {
    logError("cli.runSeoCli", "The command line arguments are not valid, so the tool stops with exit code 2.", error);
    stderr.write(`${error.message}\n\n${CLI_USAGE}`);
    return { options: null, exitCode: CLI_EXIT.Usage };
  }
  if (options.help) {
    stdout.write(CLI_USAGE);
    return { options, exitCode: CLI_EXIT.Passed };
  }
  if (options.version) {
    stdout.write(`${PACKAGE_VERSION}\n`);
    return { options, exitCode: CLI_EXIT.Passed };
  }
  if (options.target === null) {
    stderr.write(`A directory or URL is required.\n\n${CLI_USAGE}`);
    return { options, exitCode: CLI_EXIT.Usage };
  }
  return { options, exitCode: undefined };
}

async function runTargetAudit(options, pageMode, io, stderr) {
  let isDirectory = false;
  try {
    isDirectory = statSync(options.target).isDirectory();
  } catch (error) {
    logWarning("cli.runSeoCli", `The target ${options.target} is not a readable path, so it is treated as a URL.`, error);
    isDirectory = false;
  }
  if (isDirectory && pageMode) {
    stderr.write("Page flags apply only to URL audits.\n");
    return { exitCode: CLI_EXIT.Usage };
  }
  if (isDirectory) {
    return auditDirectory(options.target, stderr);
  }
  if (!/^https?:\/\//i.test(options.target)) {
    const suggestion = httpsSuggestion(options.target);
    stderr.write(
      suggestion
        ? `Did you mean ${suggestion}?\n\n${CLI_USAGE}`
        : `The directory does not exist: ${options.target}.\n\n${CLI_USAGE}`,
    );
    return { exitCode: CLI_EXIT.Usage };
  }
  return runAudit(options.target, pageMode, options, io, stderr);
}

function auditDirectory(target, stderr) {
  try {
    return { result: auditRepository(target) };
  } catch (error) {
    logError("cli.runSeoCli", `The repository audit of ${target} failed, so the tool stops with exit code 2.`, error);
    stderr.write(`${error.message}\n`);
    return { exitCode: CLI_EXIT.Usage };
  }
}

function isPassing(result, options, pageMode) {
  if (pageMode) {
    return pagesPass(result, options);
  }
  return result.report.passed && (options.failUnder === null || result.report.score >= options.failUnder);
}

function pagesPass(result, options) {
  const hasErrors = result.findings.some((finding) => finding.severity === "error")
    || result.pages.some((page) => page.findings.some((finding) => finding.severity === "error"));
  if (hasErrors) {
    return false;
  }
  if (options.failUnder === null) {
    return true;
  }
  const minimum = result.summary.pageScoreMin;
  return result.score >= options.failUnder && (minimum === null || minimum >= options.failUnder);
}

/** A bare host name with an optional port: what a mistyped URL looks like when it carries no scheme. */
const HOST_NAME_TARGET = /^(?:[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,24}(?::\d{1,5})?$/;

/**
 * The https URL a bare host name most likely means, or null when the target is a path or a file name. A missing
 * directory should say so, but a target like "www.example.com" is a URL without its scheme, not a directory.
 */
function httpsSuggestion(target) {
  const value = String(target).trim();
  return HOST_NAME_TARGET.test(value) ? `https://${value}` : null;
}

function nextValue(args, index, option) {
  if (index + 1 >= args.length) {
    throw new TypeError(`${option} needs a value.`);
  }
  return args[index + 1];
}

function parseScore(value) {
  if (!/^\d+$/.test(value)) {
    throw new TypeError("--fail-under needs a score from 0 to 100.");
  }
  const score = Number.parseInt(value, 10);
  if (score < 0 || score > 100) {
    throw new TypeError("--fail-under needs a score from 0 to 100.");
  }
  return score;
}

function parseUserAgent(value) {
  const agent = String(value).trim();
  if (agent === "") {
    throw new TypeError("--user-agent needs a value.");
  }
  return agent;
}

function parseMaxUrls(value) {
  if (!/^\d+$/.test(value)) {
    throw new TypeError("--max-urls needs a whole number that is 0 or more.");
  }
  return Number.parseInt(value, 10);
}

function parsePageUrl(value) {
  if (!/^https?:\/\//i.test(value)) {
    throw new TypeError("--page-url needs an absolute http or https URL.");
  }
  try {
    new URL(value);
  } catch (error) {
    logError("cli.parsePageUrl", `The --page-url value ${value} is not a URL, so the argument is rejected.`, error);
    throw new TypeError("--page-url needs an absolute http or https URL.", { cause: error });
  }
  return value;
}

function parseUrlFile(value) {
  if (String(value).trim() === "") {
    throw new TypeError("--url-file needs a path.");
  }
  return value;
}

function parseMaxPages(value) {
  if (!/^\d+$/.test(value)) {
    throw new TypeError("--max-pages needs a whole number from 1 to 500.");
  }
  const maxPages = Number.parseInt(value, 10);
  if (maxPages < 1 || maxPages > 500) {
    throw new TypeError("--max-pages needs a whole number from 1 to 500.");
  }
  return maxPages;
}

function parseConcurrency(value) {
  if (!/^\d+$/.test(value)) {
    throw new TypeError("--concurrency needs a whole number from 1 to 16.");
  }
  const concurrency = Number.parseInt(value, 10);
  if (concurrency < 1 || concurrency > 16) {
    throw new TypeError("--concurrency needs a whole number from 1 to 16.");
  }
  return concurrency;
}

function parseTimeout(value) {
  const seconds = Number(value);
  if (!Number.isFinite(seconds) || seconds <= 0 || seconds > 600) {
    throw new TypeError("--timeout needs a number of seconds from 0 to 600.");
  }
  return Math.round(seconds * 1000);
}

async function runAudit(target, pageMode, options, io, stderr) {
  const resolveHost = io.resolveHost ?? resolveWithDns;
  // Without an injected fetch the audit connects through the guarded resolver, so a host cannot rebind to a
  // private address between the check and the connection.
  const fetchImpl = io.fetch ?? (await createGuardedFetch(resolveHost, options.allowPrivateHosts));
  const timedFetch = buildTimedFetch(fetchImpl, options);
  const pageUrls = readPageUrls(options, stderr);
  if (pageUrls.exitCode !== undefined) {
    return { exitCode: pageUrls.exitCode };
  }
  try {
    const result = pageMode
      ? await auditPages(target, buildPagesOptions(options, pageUrls.urls, timedFetch, resolveHost))
      : await auditSite(target, buildSiteOptions(options, timedFetch, resolveHost));
    return { result };
  } catch (error) {
    return reportAuditError(target, error, stderr);
  }
}

function buildTimedFetch(fetchImpl, options) {
  // A chosen User-Agent must survive every hop, including through the platform fetch an --allow-private-hosts
  // audit falls back to, so it is set here rather than left to the transport.
  const agentFetch = options.userAgent
    ? (url, init = {}) => fetchImpl(url, { ...init, headers: withUserAgent(init.headers, options.userAgent) })
    : fetchImpl;
  return (url, init = {}) => agentFetch(url, { ...init, signal: AbortSignal.timeout(options.timeoutMs) });
}

function readPageUrls(options, stderr) {
  const pageUrls = [...options.pageUrls];
  if (options.urlFile === null) {
    return { urls: pageUrls, exitCode: undefined };
  }
  let text;
  try {
    text = readFileSync(options.urlFile, "utf8");
  } catch (error) {
    logError("cli.runSeoCli", `The URL file ${options.urlFile} could not be read, so the tool stops with exit code 2.`, error);
    stderr.write(`${error.message}\n`);
    return { urls: pageUrls, exitCode: CLI_EXIT.Usage };
  }
  for (const line of text.split(/\r?\n/)) {
    const trimmed = line.trim();
    if (trimmed !== "" && !trimmed.startsWith("#")) {
      pageUrls.push(trimmed);
    }
  }
  return { urls: pageUrls, exitCode: undefined };
}

function buildPagesOptions(options, pageUrls, timedFetch, resolveHost) {
  return {
    fetch: timedFetch,
    checkMarkdown: options.checkMarkdown,
    checkLinks: options.checkLinks,
    maxUrls: options.maxUrls,
    concurrency: options.concurrency,
    allowPrivateHosts: options.allowPrivateHosts,
    resolveHost,
    pages: {
      source: options.pages ? "sitemap" : "list",
      urls: options.pages ? undefined : pageUrls,
      maxPages: options.maxPages,
      concurrency: options.concurrency,
    },
  };
}

function buildSiteOptions(options, timedFetch, resolveHost) {
  return {
    fetch: timedFetch,
    checkMarkdown: options.checkMarkdown,
    checkLinks: options.checkLinks,
    maxUrls: options.maxUrls,
    concurrency: options.concurrency,
    allowPrivateHosts: options.allowPrivateHosts,
    resolveHost,
  };
}

function reportAuditError(target, error, stderr) {
  logError("cli.runSeoCli", `The audit of ${target} failed, so the tool stops.`, error);
  if (error instanceof TypeError) {
    stderr.write(`${error.message}\n`);
    return { exitCode: CLI_EXIT.Usage };
  }
  stderr.write(`The audit failed: ${error.message}\n`);
  return { exitCode: CLI_EXIT.Failed };
}

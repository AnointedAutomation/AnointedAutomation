// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The `anointed-a11y` command, in the shape of `js/anointed-seo/src/cli.js`: `CLI_EXIT`, `CLI_USAGE`, `parseCliArgs(argv)`
 * and `runA11yCli(argv, io)`, which returns the exit code instead of calling `process.exit`, so a test calls the same code
 * the command runs. Exit code 0 is a pass, 1 is a gate failure and 2 is a bad argument or an unreadable input file, the
 * same codes as the .NET tool.
 */

import { readFileSync, writeFileSync } from "node:fs";
import { AxeImportError, parseAxeResults } from "./axe-import.js";
import { auditSite, DEFAULT_DELAY_MS, MAX_DELAY_MS } from "./crawl.js";
import { baselineFromSite, evaluateGate, parseBaseline } from "./gate.js";
import { logError, pacingSuffix } from "./log.js";
import { ruleRegistry } from "./registry.js";
import { toHtml, toJson, toMarkdown, toText } from "./report.js";
import { toSarif } from "./sarif.js";

/** Exit codes of the anointed-a11y command. */
export const CLI_EXIT = Object.freeze({
  Passed: 0,
  GateFailed: 1,
  Usage: 2,
});

/** The command's help text. */
export const CLI_USAGE = [
  "Usage: anointed-a11y <url> [--options]",
  "",
  "Audits a site against WCAG 2.2 AA, writes a plain-language report and fails the build on new problems.",
  "",
  "Options:",
  "  --format <text|markdown|html|json|sarif>  Report format (default text).",
  "  --output <path>       Write the report to a file instead of the terminal.",
  "  --fail-under <n>      How many new problems still pass (default 0).",
  "  --max-pages <n>       How many pages to audit, 1 to 500 (default 50).",
  "  --delay-ms <n>        Milliseconds to wait between two reads, 0 to 600000 (default 250).",
  "  --url <page>          Audit one more page; repeat the option for more.",
  "  --axe-results <path>  Merge an axe-core JSON result; repeat the option for more pages.",
  "  --baseline <path>     Do not count the problems this baseline accepts.",
  "  --write-baseline <path>  Write this run's problems as a baseline file.",
  "  --list-rules          List every rule, its WCAG criterion and its impact.",
  "  --help, -h            Show this help.",
  "  --version             Show the version.",
  "",
  "Exit codes:",
  "  0  the run passes the gate, or the call asked for help, version or the rule list",
  "  1  the run has more new problems than --fail-under allows, or it read no page",
  "  2  an argument or an input file was invalid",
  "",
  "The tool reads HTML only. Color contrast, focus order, keyboard traps, target size and content on hover need a",
  "browser and a person, and axe-core JSON covers them when you merge it with --axe-results.",
  "",
].join("\n");

const MAX_FAIL_UNDER = 100000;
const FORMATS = new Set(["text", "markdown", "md", "html", "json", "sarif"]);

/** A bad argument: the call cannot run, and the tool answers with exit code 2. */
export class CliArgumentError extends Error {}

/** Reads the version from the package manifest, so --version never guesses. */
function version() {
  const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));
  if (typeof manifest.version !== "string" || manifest.version === "") {
    throw new Error("The package manifest carries no version, so --version cannot answer.");
  }
  return manifest.version;
}

/** Reads a whole number in a range. */
function number(value, option, min, max) {
  if (!/^\d+$/.test(value)) {
    throw new CliArgumentError(`The option ${option} needs a whole number, not '${value}'.`);
  }
  const parsed = Number(value);
  if (parsed < min || parsed > max) {
    throw new CliArgumentError(`The option ${option} takes ${min} to ${max}, not ${value}.`);
  }
  return parsed;
}

/**
 * Parses the command line.
 * @param {string[]} argv The arguments after the executable name.
 * @returns {object} The options.
 * @throws {CliArgumentError} An option is unknown, a value is missing or out of range, or no site is named.
 */
export function parseCliArgs(argv) {
  const args = [...(argv === undefined ? [] : argv)];
  const options = {
    help: false,
    version: false,
    listRules: false,
    siteUrl: null,
    pageUrls: [],
    format: "text",
    outputPath: null,
    failUnder: 0,
    maxPages: 50,
    delayMs: DEFAULT_DELAY_MS,
    axePaths: [],
    baselinePath: null,
    writeBaselinePath: null,
  };

  const next = (index, option) => {
    if (index + 1 >= args.length || args[index + 1] === "") {
      throw new CliArgumentError(`The option ${option} needs a value.`);
    }
    return args[index + 1];
  };

  for (let index = 0; index < args.length; index++) {
    const argument = args[index];
    const handler = OPTION_HANDLERS[argument];
    if (handler !== undefined) {
      index = handler(args, options, next, index, argument);
      continue;
    }
    if (argument.startsWith("-")) {
      throw new CliArgumentError(`Unknown option '${argument}'.`);
    }
    if (options.siteUrl !== null) {
      throw new CliArgumentError(`The call names two sites ('${options.siteUrl}' and '${argument}'). Name one, and put extra pages after --url.`);
    }
    options.siteUrl = argument;
  }

  if (!options.help && !options.version && !options.listRules && options.siteUrl === null) {
    throw new CliArgumentError("Name the site to audit, or ask for --help.");
  }

  return options;
}

const OPTION_HANDLERS = Object.assign(Object.create(null), {
  "--help": flag("help"),
  "-h": flag("help"),
  "--version": flag("version"),
  "--list-rules": flag("listRules"),
  "--format": handleFormat,
  "--output": take("outputPath"),
  "--fail-under": takeNumber("failUnder", 0, MAX_FAIL_UNDER),
  "--max-pages": takeNumber("maxPages", 1, 500),
  "--delay-ms": takeNumber("delayMs", 0, MAX_DELAY_MS),
  "--url": takeItem("pageUrls"),
  "--axe-results": takeItem("axePaths"),
  "--baseline": take("baselinePath"),
  "--write-baseline": take("writeBaselinePath"),
});

function flag(key) {
  return (args, options, next, index) => {
    options[key] = true;
    return index;
  };
}

function take(key) {
  return (args, options, next, index, argument) => {
    options[key] = next(index, argument);
    return index + 1;
  };
}

function takeNumber(key, min, max) {
  return (args, options, next, index, argument) => {
    options[key] = number(next(index, argument), argument, min, max);
    return index + 1;
  };
}

function takeItem(key) {
  return (args, options, next, index, argument) => {
    options[key].push(next(index, argument));
    return index + 1;
  };
}

function handleFormat(args, options, next, index, argument) {
  const value = next(index, argument);
  if (!FORMATS.has(value.toLowerCase())) {
    throw new CliArgumentError(`The option --format takes text, markdown, html, json or sarif, not '${value}'.`);
  }
  options.format = value.toLowerCase() === "md" ? "markdown" : value.toLowerCase();
  return index + 1;
}

/** Writes every rule of the kit. */
function rules(writer) {
  for (const rule of ruleRegistry.allRules()) {
    writer.write(`${rule.id}  WCAG ${rule.criteria.join(", ")}  level ${rule.level === 2 ? "AA" : "A"}  ${impactName(rule.impact)}\n`);
    writer.write(`    ${rule.help}\n`);
    writer.write(`    ${rule.helpUrl}\n`);
  }
}

/** The lower-case impact name. */
function impactName(impact) {
  return impact === 4 ? "critical" : impact === 3 ? "serious" : impact === 2 ? "moderate" : "minor";
}

/** The report in the format the call asked for. */
function report(site, format) {
  switch (format) {
    case "markdown":
      return toMarkdown(site);
    case "html":
      return toHtml(site);
    case "json":
      return toJson(site);
    case "sarif":
      return toSarif(site);
    default:
      return toText(site);
  }
}

/** Parses the command line, turning a bad argument into exit code 2 and the usage text. */
function parseOptions(argv, stderr) {
  try {
    return { options: parseCliArgs(argv), exitCode: undefined };
  } catch (error) {
    logError("cli.parseArguments", "The arguments are invalid, so the tool stops with exit code 2.", error);
    stderr.write(`${error.message}\n\n${CLI_USAGE}`);
    return { options: null, exitCode: CLI_EXIT.Usage };
  }
}

/** Answers --help, --version and --list-rules, or returns undefined when the call is an audit. */
function writeInfoOption(options, stdout) {
  if (options.help) {
    stdout.write(CLI_USAGE);
    return CLI_EXIT.Passed;
  }
  if (options.version) {
    stdout.write(`${version()}\n`);
    return CLI_EXIT.Passed;
  }
  if (options.listRules) {
    rules(stdout);
    return CLI_EXIT.Passed;
  }
  return undefined;
}

/** Reads the axe results files and the baseline, turning an unreadable input into exit code 2. */
function loadInputs(options, stderr) {
  let imports = [];
  let baseline = null;
  try {
    for (const path of options.axePaths) {
      imports = imports.concat(parseAxeResults(readFileSync(path, "utf8"), path));
    }
    if (options.baselinePath !== null) {
      baseline = parseBaseline(readFileSync(options.baselinePath, "utf8"));
    }
  } catch (error) {
    logError("cli.main", "An axe results file or the baseline could not be read, so the tool stops with exit code 2.", error);
    stderr.write(error instanceof AxeImportError ? `anointed-a11y: ${error.message}\n` : `${error.message}\n`);
    return { imports, baseline, exitCode: CLI_EXIT.Usage };
  }
  return { imports, baseline, exitCode: undefined };
}

/** Runs the site audit, turning a failed audit into exit code 2. */
async function runAudit(options, io, imports, stderr) {
  try {
    const site = await auditSite(options.siteUrl, {
      maxPages: options.maxPages,
      delayMs: options.delayMs,
      pageUrls: options.pageUrls,
      axeImports: imports,
      fetcher: io.fetcher,
    });
    return { site, exitCode: undefined };
  } catch (error) {
    logError("cli.main", "The audit of the site failed, so the tool stops with exit code 2.", error);
    stderr.write(`${error.message}\n`);
    return { site: null, exitCode: CLI_EXIT.Usage };
  }
}

/** Writes the report and, when asked, the baseline file. */
function writeReport(site, options, stdout) {
  const text = report(site, options.format);
  if (options.outputPath === null) {
    stdout.write(text.endsWith("\n") ? text : `${text}\n`);
  } else {
    writeFileSync(options.outputPath, text);
  }
  if (options.writeBaselinePath !== null) {
    writeFileSync(options.writeBaselinePath, baselineFromSite(site).toJson());
  }
}

/** Builds the one-line gate summary written to stderr. */
function summaryLine(site, gate, delayMs) {
  const pages = site.pagesAudited === 1 ? "" : "s";
  const problems = gate.newFailed === 1 ? "" : "s";
  const readNothing = gate.readNothing ? " No page could be read, so the gate fails." : "";
  return `anointed-a11y: read ${gate.pagesRead} of ${site.pagesAudited} `
    + `page${pages}; `
    + `${gate.newFailed} new problem${problems} `
    + `(${gate.acceptedByBaseline} accepted by the baseline, ${gate.needsReview} to review), `
    + `fail-under ${gate.failUnder}: ${gate.passed ? "pass" : "fail"}. ${pacingSuffix(delayMs)}.`
    + `${readNothing}\n`;
}

/**
 * Runs the command, writing the report to stdout and problems to stderr.
 * @param {string[]} argv The arguments after the executable name.
 * @param {{stdout?: {write: Function}, stderr?: {write: Function}, fetcher?: Function}} [io] Where the answer goes, and an optional guarded fetch for a test.
 * @returns {Promise<number>} The process exit code.
 */
export async function runA11yCli(argv, io = {}) {
  const stdout = io.stdout === undefined ? process.stdout : io.stdout;
  const stderr = io.stderr === undefined ? process.stderr : io.stderr;

  const parsed = parseOptions(argv, stderr);
  if (parsed.exitCode !== undefined) {
    return parsed.exitCode;
  }

  const infoExit = writeInfoOption(parsed.options, stdout);
  if (infoExit !== undefined) {
    return infoExit;
  }

  const inputs = loadInputs(parsed.options, stderr);
  if (inputs.exitCode !== undefined) {
    return inputs.exitCode;
  }

  const audit = await runAudit(parsed.options, io, inputs.imports, stderr);
  if (audit.exitCode !== undefined) {
    return audit.exitCode;
  }

  writeReport(audit.site, parsed.options, stdout);
  const gate = evaluateGate(audit.site, parsed.options.failUnder, inputs.baseline);
  stderr.write(summaryLine(audit.site, gate, parsed.options.delayMs));
  return gate.passed ? CLI_EXIT.Passed : CLI_EXIT.GateFailed;
}

#!/usr/bin/env node
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The npx command: it audits a site, writes the plain-language report and exits on the CI gate. Exit code 0 is a pass,
 * 1 is a gate failure and 2 is a bad argument, the same codes as the .NET tool.
 */

import { readFileSync, writeFileSync } from "node:fs";
import { AxeImportError, parseAxeResults } from "./src/axe.js";
import { auditSite, DEFAULT_DELAY_MS, MAX_DELAY_MS } from "./src/crawl.js";
import { baselineFromSite, evaluateGate, parseBaseline } from "./src/gate.js";
import { logError, pacingSuffix } from "./src/log.js";
import { ruleRegistry } from "./src/registry.js";
import { toHtml, toJson, toMarkdown, toText } from "./src/report.js";
import { toSarif } from "./src/sarif.js";

const EXIT_PASS = 0;
const EXIT_GATE_FAILED = 1;
const EXIT_INVALID_ARGUMENTS = 2;
const MAX_FAIL_UNDER = 100000;
const FORMATS = new Set(["text", "markdown", "md", "html", "json", "sarif"]);

/** A bad argument: the call cannot run, and the tool answers with exit code 2. */
class CliArgumentError extends Error {}

/** Reads the version from the package manifest, so --version never guesses. */
function version() {
  const manifest = JSON.parse(readFileSync(new URL("./package.json", import.meta.url), "utf8"));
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

/** Reads the arguments of one call. */
function parseArguments(args) {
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
    switch (argument) {
      case "--help":
      case "-h":
        options.help = true;
        break;
      case "--version":
        options.version = true;
        break;
      case "--list-rules":
        options.listRules = true;
        break;
      case "--format": {
        const value = next(index, argument);
        index++;
        if (!FORMATS.has(value.toLowerCase())) {
          throw new CliArgumentError(`The option --format takes text, markdown, html, json or sarif, not '${value}'.`);
        }
        options.format = value.toLowerCase() === "md" ? "markdown" : value.toLowerCase();
        break;
      }
      case "--output":
        options.outputPath = next(index, argument);
        index++;
        break;
      case "--fail-under":
        options.failUnder = number(next(index, argument), argument, 0, MAX_FAIL_UNDER);
        index++;
        break;
      case "--max-pages":
        options.maxPages = number(next(index, argument), argument, 1, 500);
        index++;
        break;
      case "--delay-ms":
        options.delayMs = number(next(index, argument), argument, 0, MAX_DELAY_MS);
        index++;
        break;
      case "--url":
        options.pageUrls.push(next(index, argument));
        index++;
        break;
      case "--axe-results":
        options.axePaths.push(next(index, argument));
        index++;
        break;
      case "--baseline":
        options.baselinePath = next(index, argument);
        index++;
        break;
      case "--write-baseline":
        options.writeBaselinePath = next(index, argument);
        index++;
        break;
      default:
        if (argument.startsWith("-")) {
          throw new CliArgumentError(`Unknown option '${argument}'.`);
        }
        if (options.siteUrl !== null) {
          throw new CliArgumentError(`The call names two sites ('${options.siteUrl}' and '${argument}'). Name one, and put extra pages after --url.`);
        }
        options.siteUrl = argument;
        break;
    }
  }

  if (!options.help && !options.version && !options.listRules && options.siteUrl === null) {
    throw new CliArgumentError("Name the site to audit, or ask for --help.");
  }

  return options;
}

/** Writes the usage text. */
function usage(writer) {
  writer.write([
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
  ].join("\n"));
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

/** Runs the tool. */
async function main() {
  let options;
  try {
    options = parseArguments(process.argv.slice(2));
  } catch (error) {
    logError("cli.parseArguments", "The arguments are invalid, so the tool stops with exit code 2.", error);
    process.stderr.write("Run 'anointed-a11y --help' for the options.\n");
    return EXIT_INVALID_ARGUMENTS;
  }

  if (options.help) {
    usage(process.stdout);
    return EXIT_PASS;
  }
  if (options.version) {
    process.stdout.write(`${version()}\n`);
    return EXIT_PASS;
  }
  if (options.listRules) {
    rules(process.stdout);
    return EXIT_PASS;
  }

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
    if (error instanceof AxeImportError) {
      process.stderr.write(`anointed-a11y: ${error.message}\n`);
    }
    return EXIT_INVALID_ARGUMENTS;
  }

  let site;
  try {
    site = await auditSite(options.siteUrl, {
      maxPages: options.maxPages,
      delayMs: options.delayMs,
      pageUrls: options.pageUrls,
      axeImports: imports,
    });
  } catch (error) {
    logError("cli.main", "The audit of the site failed, so the tool stops with exit code 2.", error);
    return EXIT_INVALID_ARGUMENTS;
  }

  const text = report(site, options.format);
  if (options.outputPath === null) {
    process.stdout.write(text.endsWith("\n") ? text : `${text}\n`);
  } else {
    writeFileSync(options.outputPath, text);
  }

  if (options.writeBaselinePath !== null) {
    writeFileSync(options.writeBaselinePath, baselineFromSite(site).toJson());
  }

  const gate = evaluateGate(site, options.failUnder, baseline);
  process.stderr.write(`anointed-a11y: read ${gate.pagesRead} of ${site.pagesAudited} `
    + `page${site.pagesAudited === 1 ? "" : "s"}; `
    + `${gate.newFailed} new problem${gate.newFailed === 1 ? "" : "s"} `
    + `(${gate.acceptedByBaseline} accepted by the baseline, ${gate.needsReview} to review), `
    + `fail-under ${gate.failUnder}: ${gate.passed ? "pass" : "fail"}. ${pacingSuffix(options.delayMs)}.`
    + `${gate.readNothing ? " No page could be read, so the gate fails." : ""}\n`);

  return gate.passed ? EXIT_PASS : EXIT_GATE_FAILED;
}

process.exitCode = await main();

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  CLI_EXIT,
  CLI_USAGE,
  CliArgumentError,
  parseCliArgs,
  runA11yCli,
} from "../src/index.js";
import { createGuardedFetch } from "../src/crawl.js";

/** An in-memory writer, so a test reads what the command wrote. */
function memory() {
  return {
    text: "",
    write(chunk) {
      this.text += chunk;
    },
  };
}

/** A guarded fetch that answers one clean page, so no test reads the network. */
function cleanFetch() {
  return createGuardedFetch({
    read: async () => ({
      statusCode: 200,
      contentType: "text/html",
      body: Buffer.from("<!DOCTYPE html><html lang=\"en\"><head><title>Test</title></head><body><main><h1>Test</h1></main></body></html>"),
      location: null,
    }),
  });
}

// Proves the exit codes are the .NET tool's: 0 pass, 1 gate failed, 2 usage.
test("CliExit_HasTheDotNetCodes", () => {
  assert.equal(CLI_EXIT.Passed, 0);
  assert.equal(CLI_EXIT.GateFailed, 1);
  assert.equal(CLI_EXIT.Usage, 2);
});

// Proves the help text names every flag of #856 and the three exit codes, so --help answers the whole question.
test("CliUsage_ListsEveryFlag", () => {
  for (const flag of ["--format", "--output", "--fail-under", "--max-pages", "--delay-ms", "--url", "--axe-results", "--baseline", "--write-baseline", "--list-rules", "--version"]) {
    assert.ok(CLI_USAGE.includes(flag), `the help text names ${flag}`);
  }
  assert.match(CLI_USAGE, /0 {2}the run passes the gate/);
  assert.match(CLI_USAGE, /1 {2}the run has more new problems/);
  assert.match(CLI_USAGE, /2 {2}an argument or an input file was invalid/);
});

// Proves the defaults are the documented ones, so a bare URL matches the .NET defaults.
test("ParseCliArgs_Defaults", () => {
  const options = parseCliArgs(["https://example.com/"]);

  assert.equal(options.siteUrl, "https://example.com/");
  assert.equal(options.format, "text");
  assert.equal(options.failUnder, 0);
  assert.equal(options.maxPages, 50);
  assert.equal(options.delayMs, 250);
  assert.deepEqual(options.pageUrls, []);
  assert.deepEqual(options.axePaths, []);
  assert.equal(options.outputPath, null);
  assert.equal(options.baselinePath, null);
});

// Proves --format md is accepted as the same format as markdown.
test("ParseCliArgs_FormatMdIsMarkdown", () => {
  assert.equal(parseCliArgs(["https://example.com/", "--format", "md"]).format, "markdown");
  assert.equal(parseCliArgs(["https://example.com/", "--format", "SARIF"]).format, "sarif");
});

// Proves an unknown option is refused with its own name, so a typo cannot be ignored.
test("ParseCliArgs_UnknownFlag_Throws", () => {
  assert.throws(() => parseCliArgs(["https://example.com/", "--colour"]), (error) => error instanceof CliArgumentError && /--colour/.test(error.message));
});

// Proves a prototype-named positional argument is treated as the site, not as an option handler.
test("ParseCliArgs_PrototypeNamedPositional_TreatedAsSite", () => {
  const options = parseCliArgs(["toString"]);

  assert.equal(options.siteUrl, "toString");
});

// Proves a flag with no value is refused and names the option.
test("ParseCliArgs_MissingValue_Throws", () => {
  assert.throws(() => parseCliArgs(["https://example.com/", "--output"]), (error) => /--output needs a value/.test(error.message));
});

// Proves a value outside the documented range is refused by name.
test("ParseCliArgs_OutOfRange_Throws", () => {
  assert.throws(() => parseCliArgs(["https://example.com/", "--max-pages", "501"]), (error) => /--max-pages takes 1 to 500/.test(error.message));
  assert.throws(() => parseCliArgs(["https://example.com/", "--delay-ms", "-1"]), (error) => /--delay-ms needs a whole number/.test(error.message));
});

// Proves a call with no site and no help is refused, so the tool never audits nothing by accident.
test("ParseCliArgs_NoSite_Throws", () => {
  assert.throws(() => parseCliArgs([]), (error) => /Name the site to audit/.test(error.message));
});

// Proves --help writes the usage to stdout and exits 0.
test("RunA11yCli_Help_Exit0", async () => {
  const stdout = memory();
  const status = await runA11yCli(["--help"], { stdout, stderr: memory() });

  assert.equal(status, 0);
  assert.equal(stdout.text, CLI_USAGE);
});

// Proves --version writes the package version, not a guess.
test("RunA11yCli_Version_Exit0", async () => {
  const stdout = memory();
  const status = await runA11yCli(["--version"], { stdout, stderr: memory() });

  assert.equal(status, 0);
  assert.match(stdout.text, /^\d+\.\d+\.\d+\n$/);
});

// Proves --list-rules writes one line per rule with its WCAG criterion.
test("RunA11yCli_ListRules_Exit0", async () => {
  const stdout = memory();
  const status = await runA11yCli(["--list-rules"], { stdout, stderr: memory() });

  assert.equal(status, 0);
  assert.match(stdout.text, /img-alt {2}WCAG 1\.1\.1/);
});

// Proves a bad argument writes the message and the usage to stderr and exits 2.
test("RunA11yCli_BadArgument_Exit2_WritesUsage", async () => {
  const stdout = memory();
  const stderr = memory();
  const status = await runA11yCli(["https://example.com/", "--nope"], { stdout, stderr });

  assert.equal(status, 2);
  assert.equal(stdout.text, "");
  assert.ok(stderr.text.includes("Unknown option '--nope'."));
  assert.ok(stderr.text.includes(CLI_USAGE));
});

// Proves a site the guard refuses to read fails the gate with exit 1 and a summary that says no page was read.
test("RunA11yCli_ReadsNoPage_Exit1", async () => {
  const stderr = memory();
  const status = await runA11yCli(["http://127.0.0.1/"], { stdout: memory(), stderr });

  assert.equal(status, 1);
  assert.match(stderr.text, /read 0 of 1 page;/);
  assert.match(stderr.text, /No page could be read, so the gate fails/);
});

// Proves a clean audit writes the JSON report to stdout and passes the gate with exit 0.
test("RunA11yCli_CleanRun_Exit0_WritesJson", async () => {
  const stdout = memory();
  const stderr = memory();
  const status = await runA11yCli(["https://example.com/", "--format", "json", "--fail-under", "10"], {
    stdout,
    stderr,
    fetcher: cleanFetch(),
  });

  assert.equal(status, 0, stderr.text);
  const report = JSON.parse(stdout.text);
  assert.equal(report.siteUrl, "https://example.com/");
  assert.equal(report.pagesAudited, 1);
  assert.match(stderr.text, /fail-under 10: pass/);
});

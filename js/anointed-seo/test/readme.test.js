// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";
import { parseCliArgs } from "../src/cli.js";

const readme = readFileSync(new URL("../README.md", import.meta.url), "utf8");
const rootReadme = readFileSync(new URL("../../../README.md", import.meta.url), "utf8");
const llmsIndex = JSON.parse(readFileSync(new URL("../../../llms.json", import.meta.url), "utf8"));

/** Every fenced code block in a Markdown document, with its language tag and non-empty lines. */
function codeBlocks(markdown) {
  return [...markdown.matchAll(/```([^\n]*)\n([\s\S]*?)```/g)].map((match) => ({
    language: match[1].trim(),
    lines: match[2]
      .split("\n")
      .map((line) => line.trim())
      .filter((line) => line !== ""),
  }));
}

/** Every line of a fenced block in a Markdown document, whatever its language tag. */
function documentedLines(markdown) {
  return codeBlocks(markdown).flatMap((block) => block.lines);
}

/** Splits one shell line into arguments, keeping quoted values (a User-Agent) together. */
function shellWords(line) {
  return (line.match(/"[^"]*"|'[^']*'|\S+/g) || []).map((word) =>
    (word.startsWith("\"") && word.endsWith("\"")) || (word.startsWith("'") && word.endsWith("'"))
      ? word.slice(1, -1)
      : word,
  );
}

/**
 * Proves the README never gives the reader an `npm install` or `npx` command for this package, which answers E404 on
 * the registry: every install and run command it shows can be run as written.
 */
test("the README hands out no npm install or npx command for the unpublished package", () => {
  const commands = documentedLines(readme);
  const registryCommands = commands.filter((line) =>
    /^(npm (install|i|add)|npx)\s+@anointedautomation\/anointed-seo\b/.test(line),
  );
  assert.deepEqual(registryCommands, []);
});

/**
 * Proves the README installs by cloning and running from the package folder, and that the clone commands point at the
 * real repository and at the `cli.js` this package ships.
 */
test("the README installs from a clone of the repository", () => {
  const commands = documentedLines(readme);
  assert.ok(commands.includes("git clone https://github.com/AnointedAutomation/AnointedAutomation.git"));
  assert.ok(commands.includes("cd AnointedAutomation/js/anointed-seo"));
  assert.ok(commands.includes("node cli.js --help"));
  assert.ok(existsSync(new URL("../cli.js", import.meta.url)));
});

/**
 * Proves every `node cli.js` command printed in the README parses as written with the shipped CLI, so a reader who
 * copies one (target plus documented options) gets an audit rather than a usage error.
 */
test("every node cli.js command in the README parses as written", () => {
  const commands = documentedLines(readme).filter((line) => line.startsWith("node cli.js"));
  assert.ok(commands.length >= 3);
  for (const line of commands) {
    const words = shellWords(line);
    const options = parseCliArgs(words.slice(2));
    assert.ok(options.help || options.target !== null, `README command has no target: ${line}`);
  }
});

/**
 * Proves the README tells the reader that the CLI has only the audit, because `meta`, `llms.txt` and `sitemap` are
 * library APIs and the CLI refuses each of them as a second argument instead of running a subcommand.
 */
test("the README says the CLI has no separate meta, llms.txt or sitemap commands", () => {
  assert.ok(readme.includes("there are no separate `meta`, `llms.txt` or `sitemap` commands"));
  assert.ok(readme.includes("`checkMeta`,\n`LlmsTxtBuilder` and `SitemapBuilder` are library APIs only"));
  for (const name of ["meta", "llms.txt", "sitemap"]) {
    assert.throws(
      () => parseCliArgs([name, "https://example.com"]),
      /Only one directory or URL/,
      `${name} must not be accepted as a subcommand`,
    );
  }
});

/**
 * Proves the root docs describe the same clone route: the package table no longer offers an npm install for a package
 * that is not published, and names `node cli.js` instead.
 */
test("the root README points the reader at the clone instead of npm", () => {
  assert.ok(!rootReadme.includes("npm install @anointedautomation/anointed-seo"));
  assert.ok(!rootReadme.includes("npx @anointedautomation/anointed-seo"));
  assert.ok(rootReadme.includes("node cli.js <url>` from `js/anointed-seo`"));
});

/**
 * Proves the machine readable package index agrees with the README: the package is still marked unpublished and its
 * install instruction clones the repository instead of naming a registry install.
 */
test("the llms.json package index installs from a clone", () => {
  const entry = llmsIndex.jsPackages.find((pkg) => pkg.id === "@anointedautomation/anointed-seo");
  assert.ok(entry);
  assert.equal(entry.published, false);
  assert.ok(entry.install.startsWith("git clone https://github.com/AnointedAutomation/AnointedAutomation.git"));
  assert.ok(!entry.install.includes("npm install"));
});

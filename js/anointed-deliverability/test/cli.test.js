// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { readFileSync } from "node:fs";
import test from "node:test";
import { fileURLToPath } from "node:url";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { run } from "../src/cli.js";
import { FakeDnsResolver } from "./fake-resolver.js";

const packageRoot = fileURLToPath(new URL("..", import.meta.url));
const packageJson = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));
const goldenRoot = new URL("../../../dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/cli/", import.meta.url);

const CHECK_ARGUMENTS = "check example.org --selector s1 --sender-ip 192.0.2.10 --marketing --bulk --spam-rate 0.05".split(" ");

const PUBLIC_KEY =
  "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAnw1tXME99Hh+I4ClwH+oTU3xd0fz5s591bHDdiYfpZPBRiY3yela8jOHKJB2vI+D9SUN7cTxNy0NyVaaRl2cF0KKs42CxzI7XGYHgZ/FjXk+by8p8Tut58w8RZJu1JG9UonIkF5dqQSgBepuiE5hXRiovmiQp+ASVXAH/I6PIRyss+EHXZp1fYS7yXa2kNMnl1OPEg9QrsLqs3mpRwOi4RrOJqTINoEZouug4Lkj3jx/38eY4UOg27QmGGLC9bQa1jvkONFFvPH75h00FjdGxrOmCtELNYc6gP3mN28k20FtI13VwjDrzzV0I3C43UiqaRKc8sQifZcfJ2O4zq073QIDAQAB";

// Proves --help prints the usage to standard output and exits 0, the same text the .NET tool prints.
test("help_printsUsage_exit0", async () => {
  const io = recorder();

  assert.equal(await run(["--help"], io), 0);
  assert.match(io.output(), /^Usage: anointed-deliverability <command> \[options\]\n/);
  assert.equal(io.error(), "");
});

// Proves no arguments is a usage error that prints the usage to standard error, not a silent success.
test("noArguments_exit2_printsUsage", async () => {
  const io = recorder();

  assert.equal(await run([], io), 2);
  assert.match(io.error(), /^warning: A command is required\.\nA command is required\.\n\nUsage: /);
});

// Proves the readable text of a compliant check is the shared parity golden, byte for byte, including the score and
// the six not-assessed info findings.
test("check_compliant_matchesTextGolden", async () => {
  const io = recorder(compliantResolver());

  assert.equal(await run(CHECK_ARGUMENTS, io), 0);
  assert.equal(io.output(), golden("check-compliant.txt"));
  assert.equal(io.error(), "");
});

// Proves --json prints exactly the shared parity golden, so the command, target, score, counts and findings match the
// .NET tool's JSON shape.
test("check_compliantJson_matchesGolden", async () => {
  const io = recorder(compliantResolver());

  assert.equal(await run([...CHECK_ARGUMENTS, "--json"], io), 0);
  assert.equal(io.output(), golden("check-compliant.json"));
});

// Proves the sms command reads the shared parity fixture and reports its findings, with no score in the JSON because
// only check carries one.
test("sms_vagueJson_matchesGolden", async () => {
  const io = recorder();
  const fixture = fileURLToPath(new URL("sms-vague.json", goldenRoot));

  assert.equal(await run(["sms", fixture, "--json"], io), 1);

  const report = JSON.parse(io.output());
  assert.equal(report.command, "sms");
  assert.equal(report.target, fixture);
  assert.equal(report.passed, false);
  assert.equal("score" in report, false);
  assert.ok(report.findings.some((finding) => finding.code === "campaign.description-vague"));
});

// Proves an unknown flag is a usage error with the .NET message, so a mistyped option never runs a check.
test("unknownFlag_exit2_withDotnetMessage", async () => {
  const io = recorder();

  assert.equal(await run(["check", "example.org", "--transactional", "--nope"], io), 2);
  assert.match(io.error(), /^warning: Unknown option: --nope\.\nUnknown option: --nope\.\n\nUsage: /);
});

// Proves --fail-under above the score exits 1 even when no finding is an error, because the score is below the floor.
test("failUnder_aboveScore_exit1", async () => {
  const resolver = compliantResolver();
  resolver.set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.ok, ["v=DMARC1; p=none"]));
  const io = recorder(resolver);

  assert.equal(await run([...CHECK_ARGUMENTS, "--fail-under", "100"], io), 1);
  assert.match(io.output(), /dmarc\.no-rua/);
  assert.doesNotMatch(io.output(), /ERROR /);
});

// Proves --version prints the version in package.json, so the npm bin never invents one.
test("version_printsPackageVersion", async () => {
  const io = recorder();

  assert.equal(await run(["--version"], io), 0);
  assert.equal(io.output(), `${packageJson.version}\n`);
});

// Proves headers - reads the header block from standard input and reports the uncovered DKIM signature.
test("headers_stdin_readsInput", async () => {
  const io = recorder(undefined, {
    stdin: "From: sender@example.org\n"
      + "List-Unsubscribe: <https://example.org/unsubscribe>\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\n"
      + "DKIM-Signature: v=1; a=rsa-sha256; d=example.org; s=s1; h=from:list-unsubscribe:list-unsubscribe-post; bh=abc; b=def\n",
  });

  assert.equal(await run(["headers", "-"], io), 0);
  assert.match(io.output(), /unsub\.signature-not-verified/);
});

// Proves run refuses an io object without both writers, so a caller that forgets one gets an error instead of output
// that leaks to the process streams.
test("run_withoutWriters_throws", async () => {
  await assert.rejects(() => run(["--help"], { stdout: () => {} }), /stderr writer function/);
  await assert.rejects(() => run(["--help"], { stderr: () => {} }), /stdout writer function/);
  await assert.rejects(() => run(["--help"]), /io object/);
});

// Proves the published tarball ships the bin and the CLI module it wires, so npx runs the real command.
test("npmPack_listsCliAndSrcCli", () => {
  const result = spawnSync("npm", ["pack", "--dry-run", "--json"], { cwd: packageRoot, encoding: "utf8" });

  assert.equal(result.status, 0, result.stderr);
  // npm 11 returns an array. npm 12 keys the same records by package name.
  const packages = Object.values(JSON.parse(result.stdout));
  assert.equal(packages.length, 1, "npm pack must describe exactly one package");
  assert.equal(packages[0].name, packageJson.name);
  const files = packages[0].files.map((file) => file.path);
  assert.ok(files.includes("cli.js"), "npm pack must ship cli.js");
  assert.ok(files.includes("src/cli.js"), "npm pack must ship src/cli.js");
});

/**
 * Builds the compliant answers the .NET parity golden was written over, so the npm run answers the same questions.
 *
 * @returns {FakeDnsResolver} The resolver.
 */
function compliantResolver() {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.org", new DnsResult(DnsStatus.ok, ["v=spf1 ip4:192.0.2.0/24 -all"]));
  resolver.set("TXT", "s1._domainkey.example.org", new DnsResult(DnsStatus.ok, [`v=DKIM1; k=rsa; p=${PUBLIC_KEY}`]));
  resolver.set("TXT", "_dmarc.example.org", new DnsResult(DnsStatus.ok, ["v=DMARC1; p=reject; rua=mailto:dmarc@example.org"]));
  resolver.set("PTR", "192.0.2.10", new DnsResult(DnsStatus.ok, ["mail.example.org"]));
  resolver.set("A", "mail.example.org", new DnsResult(DnsStatus.ok, ["192.0.2.10"]));
  return resolver;
}

/**
 * Reads one shared golden.
 *
 * @param {string} name The file name under the parity cli folder.
 * @returns {string} The file text.
 */
function golden(name) {
  return readFileSync(new URL(name, goldenRoot), "utf8");
}

/**
 * Captures what a run prints, and passes the answers and standard input it reads.
 *
 * @param {FakeDnsResolver} [resolver] The resolver a check run uses.
 * @param {{stdin?: string}} [extra] The standard input text.
 * @returns {{output: Function, error: Function, stdout: Function, stderr: Function, stdin: string}} The io object.
 */
function recorder(resolver, extra = {}) {
  let output = "";
  let error = "";
  return {
    output: () => output,
    error: () => error,
    stdout: (text) => {
      output += text;
    },
    stderr: (text) => {
      error += text;
    },
    stdin: extra.stdin ?? "",
    resolver,
  };
}

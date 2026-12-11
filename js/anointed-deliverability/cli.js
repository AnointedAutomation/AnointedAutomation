#!/usr/bin/env node
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { audit, createNodeResolver } from "./src/index.js";

const USAGE = `Usage: anointed-deliverability <domain> --selector <name> [options]

Checks SPF, DKIM, DMARC, List-Unsubscribe and RFC 8058 one-click headers,
Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration.

Options:
  --selector <name>  A DKIM selector to read. Repeat for each selector. Required.
  --headers <file>   A JSON object of message headers to check for unsubscribe.
  --campaign <file>  A JSON campaign profile to check for 10DLC registration.
  --spam-rate <pct>  The measured spam rate percentage, which turns on the profile checks.
  --tls              The sending host offers TLS.
  --reverse-dns      Forward and reverse DNS agree for the sending address.
  --json             Write the report as JSON.
  --fail-under <n>   Exit 1 when the readiness score is below n (0 to 100).
  --help, -h         Show this help.

Exit codes:
  0  the audit passed (no error findings)
  1  at least one error finding, or the score is below --fail-under
  2  the arguments were invalid
`;

function fail(message) {
  process.stderr.write(`${message}\n\n${USAGE}`);
  process.exitCode = 2;
}

function next(args, index, name) {
  const value = args[index + 1];
  if (value === undefined || value.startsWith("-")) {
    throw new Error(`${name} needs a value.`);
  }
  return value;
}

function readJson(path, what) {
  let text;
  try {
    text = readFileSync(path, "utf8");
  } catch (error) {
    process.stderr.write(`The ${what} file ${path} could not be read: ${error.code ?? error.message}\n`);
    if (error.code === "ENOENT") {
      throw new Error(`The ${what} file ${path} does not exist.`);
    }
    throw new Error(`The ${what} file ${path} could not be read: ${error.message}`);
  }
  try {
    return JSON.parse(text);
  } catch (error) {
    throw new Error(`The ${what} file ${path} is not valid JSON: ${error.message}`);
  }
}

function readHeaders(path) {
  if (path === null) {
    return null;
  }
  const value = readJson(path, "headers");
  if (typeof value !== "object" || value === null || Array.isArray(value)) {
    throw new Error("The headers file must contain a JSON object.");
  }
  for (const [name, header] of Object.entries(value)) {
    if (typeof header !== "string") {
      throw new Error(`Header ${name} must be a string.`);
    }
  }
  return value;
}

function readCampaign(path) {
  if (path === null) {
    return null;
  }
  const value = readJson(path, "campaign");
  if (typeof value !== "object" || value === null || Array.isArray(value)) {
    throw new Error("The campaign file must contain a JSON object.");
  }
  if (typeof value.brand !== "string") {
    throw new Error("The campaign file needs a string brand.");
  }
  if (typeof value.useCase !== "string") {
    throw new Error("The campaign file needs a string useCase.");
  }
  if (typeof value.description !== "string") {
    throw new Error("The campaign file needs a string description.");
  }
  if (typeof value.optInDescription !== "string") {
    throw new Error("The campaign file needs a string optInDescription.");
  }
  if (!Array.isArray(value.sampleMessages) || value.sampleMessages.some((sample) => typeof sample !== "string")) {
    throw new Error("The campaign file needs a sampleMessages array of strings.");
  }
  for (const key of ["privacyPolicyUrl", "frequency", "dataSharingStatement"]) {
    if (value[key] !== undefined && value[key] !== null && typeof value[key] !== "string") {
      throw new Error(`The campaign ${key} must be a string.`);
    }
  }
  return {
    brand: value.brand,
    useCase: value.useCase,
    description: value.description,
    sampleMessages: value.sampleMessages,
    optInDescription: value.optInDescription,
    privacyPolicyUrl: value.privacyPolicyUrl === undefined ? null : value.privacyPolicyUrl,
    frequency: value.frequency === undefined ? null : value.frequency,
    dataSharingStatement: value.dataSharingStatement === undefined ? null : value.dataSharingStatement,
  };
}

async function main() {
  const args = process.argv.slice(2);

  if (args.length === 1 && (args[0] === "--help" || args[0] === "-h")) {
    process.stdout.write(USAGE);
    process.exitCode = 0;
    return;
  }

  const selectors = [];
  let domain = null;
  let headersFile = null;
  let campaignFile = null;
  let spamRate = null;
  let failUnder = null;
  let json = false;
  let tls = false;
  let reverseDns = false;

  try {
    for (let i = 0; i < args.length; i++) {
      const argument = args[i];
      if (argument === "--help" || argument === "-h") {
        throw new Error("--help is only valid on its own.");
      }
      if (argument === "--json") {
        json = true;
      } else if (argument === "--tls") {
        tls = true;
      } else if (argument === "--reverse-dns") {
        reverseDns = true;
      } else if (argument === "--selector") {
        selectors.push(next(args, i, "--selector"));
        i++;
      } else if (argument === "--headers") {
        headersFile = next(args, i, "--headers");
        i++;
      } else if (argument === "--campaign") {
        campaignFile = next(args, i, "--campaign");
        i++;
      } else if (argument === "--fail-under") {
        const value = next(args, i, "--fail-under");
        if (!/^\d+$/.test(value) || Number(value) > 100) {
          throw new Error("--fail-under must be a number from 0 to 100.");
        }
        failUnder = Number(value);
        i++;
      } else if (argument === "--spam-rate") {
        const value = next(args, i, "--spam-rate");
        const parsed = Number(value);
        if (!/^\d+(\.\d+)?$/.test(value) || Number.isNaN(parsed) || parsed < 0 || parsed > 100) {
          throw new Error("--spam-rate must be a percentage from 0 to 100.");
        }
        spamRate = parsed;
        i++;
      } else if (argument.startsWith("-")) {
        throw new Error(`Unknown option ${argument}.`);
      } else if (domain !== null) {
        throw new Error("Only one domain may be checked at a time.");
      } else {
        domain = argument;
      }
    }

    if (domain === null) {
      throw new Error("A domain is required.");
    }
    if (selectors.length === 0) {
      throw new Error("At least one --selector is required, for example --selector selector1.");
    }
  } catch (error) {
    fail(error.message);
    return;
  }

  let headers;
  let campaign;
  try {
    headers = readHeaders(headersFile);
    campaign = readCampaign(campaignFile);
  } catch (error) {
    fail(error.message);
    return;
  }

  const profile = spamRate === null ? null : { spamRatePercent: spamRate, tlsEnabled: tls, reverseDnsValid: reverseDns };

  let result;
  try {
    result = await audit(domain, { selectors, headers, profile, campaign }, createNodeResolver());
  } catch (error) {
    fail(error.message);
    return;
  }

  process.stdout.write(json ? `${JSON.stringify(result)}\n` : result.toText());

  if (!result.passed) {
    process.exitCode = 1;
    return;
  }
  if (failUnder !== null && result.score < failUnder) {
    process.stderr.write(`The bulk-sender readiness score ${result.score} is below --fail-under ${failUnder}.\n`);
    process.exitCode = 1;
    return;
  }
  process.exitCode = 0;
}

await main();

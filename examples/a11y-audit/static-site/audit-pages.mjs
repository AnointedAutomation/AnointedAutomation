// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Audits the three pages of the example site from the files on disk, so the run needs no server and no network. The
// crawler refuses a loopback host by design, so an example that served this folder on localhost could not be read by
// the tool. `auditPages` takes the pages in hand and runs the same rules the crawl runs.
//
// Run it with: node examples/a11y-audit/static-site/audit-pages.mjs

import { readFileSync } from "node:fs";
import {
  auditPages,
  buildReport,
  evaluateGate,
  renderReportText,
} from "../../../js/anointed-a11y-audit/src/index.js";

const here = new URL("./", import.meta.url);
const names = ["index.html", "about.html", "contact.html"];
const pages = names.map((name) => ({
  url: name === "index.html" ? "https://example.org/" : `https://example.org/${name}`,
  html: readFileSync(new URL(name, here), "utf8"),
}));

const site = auditPages("https://example.org/", pages);
const report = buildReport(site, "2026-12-12");
const gate = evaluateGate(site, 0, null);

process.stdout.write(renderReportText(report));
process.stdout.write(`Gate: ${gate.newFailed} new problems, fail-under ${gate.failUnder}, ${gate.passed ? "pass" : "fail"}.\n`);
process.exitCode = gate.passed ? 0 : 1;

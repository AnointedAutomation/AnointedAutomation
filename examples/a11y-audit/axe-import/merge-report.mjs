// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Audits the home page of the example site from the file on disk, merges the checked-in axe-core result and prints the
// plain-language text report, so a rendered-only failure such as color contrast sits next to the native findings. The
// run needs no server and no network. `run.sh` shows the same import through the CLI.
//
// Run it with: node examples/a11y-audit/axe-import/merge-report.mjs

import { readFileSync } from "node:fs";
import {
  A11ySource,
  auditPages,
  buildReport,
  evaluateGate,
  mergeAxeResults,
  parseAxeResults,
  renderReportText,
} from "../../../js/anointed-a11y-audit/src/index.js";

const here = new URL("./", import.meta.url);
const home = readFileSync(new URL("../static-site/index.html", here), "utf8");
const axeJson = readFileSync(new URL("axe-home.json", here), "utf8");

const native = auditPages("http://localhost:8080/", [{ url: "http://localhost:8080/", html: home }]);
const imports = parseAxeResults(axeJson, "axe-home.json");
const site = mergeAxeResults(native, imports);

process.stdout.write(renderReportText(buildReport(site, "2026-12-12")));

const imported = site.pages[0].findings.filter((finding) => finding.source === A11ySource.Axe);
process.stdout.write(`Imported from axe-core: ${imported.length} finding(s).\n`);

const gate = evaluateGate(site, 0, null);
process.stdout.write(`Gate: ${gate.newFailed} new problems, fail-under ${gate.failUnder}, ${gate.passed ? "pass" : "fail"}.\n`);
process.exitCode = gate.passed ? 0 : 1;

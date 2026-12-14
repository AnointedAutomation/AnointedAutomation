// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Runs the SPF and DMARC checks for example.org with no network. The answers are the ones in
// dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/dns/spf-missing-includes.json, so the run prints the
// same findings on every machine. Run it with: node examples/deliverability/node/check.mjs

import {
  checkDmarc,
  checkSpf,
  DeliverabilityReport,
  DnsResult,
  DnsStatus,
} from "../../../js/anointed-deliverability/src/index.js";

const spfRecords = ["v=spf1 include:nil1.example.org include:nil2.example.org include:nil3.example.org -all"];
const dmarcRecords = ["v=DMARC1; p=none; rua=mailto:dmarc@example.org"];

// A resolver that answers from a fixed map, which is how every test and example runs without DNS. A real caller
// passes createNodeDnsResolver instead.
const resolver = {
  queryTxt: async (name) => {
    if (name === "example.org") {
      return new DnsResult(DnsStatus.ok, spfRecords);
    }

    if (name === "_dmarc.example.org") {
      return new DnsResult(DnsStatus.ok, dmarcRecords);
    }

    return new DnsResult(DnsStatus.nxdomain, []);
  },
  queryA: async () => new DnsResult(DnsStatus.nodata, []),
  queryAaaa: async () => new DnsResult(DnsStatus.nodata, []),
  queryMx: async () => new DnsResult(DnsStatus.nodata, []),
  queryPtr: async () => new DnsResult(DnsStatus.nxdomain, []),
  queryCname: async () => new DnsResult(DnsStatus.nodata, []),
};

const spf = await checkSpf("example.org", resolver);
const dmarc = await checkDmarc("example.org", "example.org", resolver);

const report = new DeliverabilityReport();
for (const finding of spf.findings) {
  report.add(finding);
}

for (const finding of dmarc.findings) {
  report.add(finding);
}

console.log("Domain: example.org");
console.log(`SPF record: ${String(spf.record)}`);
console.log(`DMARC policy: ${dmarc.effectivePolicy}`);

// GitHub gives a heading the code in lower case with the dots removed, so spf.include-missing becomes
// #spfinclude-missing. A dotted anchor matches no heading.
function guideAnchor(code) {
  return code.toLowerCase().replaceAll(".", "");
}

for (const finding of report.findings) {
  console.log(`[${finding.severity}] ${finding.code}: ${finding.message}`);
  console.log(`  Fix: see docs/deliverability/fix-guide.md#${guideAnchor(finding.code)}`);
}

console.log(`Errors: ${report.errorCount}, warnings: ${report.warningCount}.`);
process.exitCode = report.passed ? 0 : 1;

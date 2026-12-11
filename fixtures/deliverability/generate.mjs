// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Regenerates `expected.json`, `expected.score` and `expected.codes` inside every fixture, from the npm package. Run it
// after a deliberate behavior change, then run both stacks' tests: the .NET test asserts the same expected JSON.

import { readdirSync, readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { audit } from "../../js/anointed-deliverability/src/index.js";
import { resolverFromFixture } from "../../js/anointed-deliverability/test/fixture-resolver.js";

const folder = fileURLToPath(new URL(".", import.meta.url));

for (const file of readdirSync(folder).filter((name) => name.endsWith(".json") && name !== "codes.json").sort()) {
  const path = new URL(file, import.meta.url);
  const fixture = JSON.parse(readFileSync(path, "utf8"));
  const result = await audit(
    fixture.domain,
    { selectors: fixture.selectors, headers: fixture.headers, profile: fixture.profile, campaign: fixture.campaign },
    resolverFromFixture(fixture),
  );
  fixture.expected = {
    score: result.score,
    codes: result.report.findings.map((finding) => `${finding.code}:${finding.severity}`),
    json: JSON.stringify(result),
  };
  writeFileSync(path, `${JSON.stringify(fixture, null, 2)}\n`);
  process.stdout.write(`wrote ${file}\n`);
}

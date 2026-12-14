// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { auditSite } from "../src/audit.js";

const PAGE =
  '<html lang="en"><head><title>A complete page title for the snapshot</title>' +
  '<meta name="description" content="A description that is long enough to read well in a search result.">' +
  '<link rel="canonical" href="https://example.com/"></head><body><h1>Snapshot</h1></body></html>';

const PUBLIC_RESOLVER = async () => ["93.184.216.34"];

const fetchImpl = async (url) =>
  url === "https://example.com/"
    ? new Response(PAGE, { status: 200, headers: { "content-type": "text/html" } })
    : new Response("", { status: 404, headers: { "content-type": "text/plain" } });

/** Runs the fixed audit the snapshot was taken from. */
async function run() {
  return auditSite("https://example.com/", {
    fetch: fetchImpl,
    resolveHost: PUBLIC_RESOLVER,
    checkLinks: false,
    checkMarkdown: false,
  });
}

/** Proves the readable and JSON reports of a fixed audit are byte identical to the committed snapshot. */
test("ToText_And_ToJson_UnchangedAfterRefactor", async () => {
  const result = await run();
  const text = readFileSync(new URL("./fixtures/seo-audit-snapshot.txt", import.meta.url), "utf8");
  const json = readFileSync(new URL("./fixtures/seo-audit-snapshot.json", import.meta.url), "utf8");

  assert.equal(result.toText(), text);
  assert.equal(result.toJson(), json);
});

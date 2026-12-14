// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { Readable } from "node:stream";
import { DEFAULT_USER_AGENT, createPinnedFetch } from "../src/host-guard.js";

const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));
const publicResolver = async () => ["93.184.216.34"];

function recordingTransport(requests) {
  return {
    request(url, options, callback) {
      requests.push({ url, options });
      return {
        on() {},
        end() {
          const incoming = Readable.from([Buffer.from("ok")]);
          incoming.statusCode = 200;
          incoming.statusMessage = "OK";
          incoming.headers = { "content-type": "text/plain" };
          callback(incoming);
        },
      };
    },
  };
}

/**
 * Proves that the guarded fetch identifies itself with the kit's own name and version when the caller sends no
 * User-Agent, so a WAF that answers an anonymous request with 403 answers the audit instead of rejecting it.
 */
test("createPinnedFetch_SendsTheKitUserAgent_WhenTheCallerSuppliesNone", async () => {
  const requests = [];
  const transport = recordingTransport(requests);
  const fetchImpl = createPinnedFetch({ https: transport, http: transport, Readable }, publicResolver);

  const response = await fetchImpl("https://example.com/robots.txt");

  assert.equal(requests.length, 1);
  assert.equal(
    requests[0].options.headers["user-agent"],
    `anointed-seo/${manifest.version} (+https://github.com/AnointedAutomation/AnointedAutomation)`,
  );
  assert.equal(requests[0].options.headers["user-agent"], DEFAULT_USER_AGENT);
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "ok");
});

/**
 * Proves that a User-Agent the caller supplies is sent unchanged and no second one is added, so a WAF allowlist can
 * name its own agent string.
 */
test("createPinnedFetch_KeepsTheCallerSuppliedUserAgent", async () => {
  const requests = [];
  const transport = recordingTransport(requests);
  const fetchImpl = createPinnedFetch({ https: transport, http: transport, Readable }, publicResolver);

  await fetchImpl("https://example.com/", { headers: { "User-Agent": "anointed-seo-trial/1.0" } });

  assert.deepEqual(requests[0].options.headers, { "User-Agent": "anointed-seo-trial/1.0" });
});

/**
 * Proves that the default User-Agent is added beside the headers the audit already sends, so adding it never drops
 * the Accept header the Markdown negotiation check depends on.
 */
test("createPinnedFetch_KeepsTheAcceptHeader_BesideTheDefaultUserAgent", async () => {
  const requests = [];
  const transport = recordingTransport(requests);
  const fetchImpl = createPinnedFetch({ https: transport, http: transport, Readable }, publicResolver);

  await fetchImpl("https://example.com/", { headers: { accept: "text/markdown" } });

  assert.deepEqual(requests[0].options.headers, {
    accept: "text/markdown",
    "user-agent": DEFAULT_USER_AGENT,
  });
});

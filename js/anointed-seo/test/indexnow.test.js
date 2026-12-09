// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  BING_ENDPOINT,
  createIndexNowKeyHandler,
  createIndexNowKeyWebHandler,
  createKey,
  DEFAULT_ENDPOINT,
  handleIndexNowKey,
  IndexNowClient,
  INDEXNOW_ENGINES,
  IndexNowOptions,
  IndexNowStatus,
  isValidKey,
  keyFileContent,
  mapStatus,
  MAX_URLS_PER_CALL,
  resolveHost,
  YANDEX_ENDPOINT,
} from "../src/indexnow.js";

const KEY = "0123456789abcdef0123456789abcdef";

function recorder(status = 200, body = "") {
  const calls = [];
  const fetchImpl = async (url, init) => {
    calls.push({ url, init });
    return {
      status,
      statusText: status === 200 ? "OK" : "",
      text: async () => body,
    };
  };
  return { calls, fetchImpl };
}

test("mapStatus covers every answer", () => {
  assert.equal(mapStatus(200), IndexNowStatus.Ok);
  assert.equal(mapStatus(202), IndexNowStatus.Accepted);
  assert.equal(mapStatus(400), IndexNowStatus.BadRequest);
  assert.equal(mapStatus(403), IndexNowStatus.Forbidden);
  assert.equal(mapStatus(422), IndexNowStatus.Unprocessable);
  assert.equal(mapStatus(429), IndexNowStatus.TooManyRequests);
  assert.equal(mapStatus(500), IndexNowStatus.Failed);
  assert.equal(mapStatus(418), IndexNowStatus.Failed);
});

test("submits the documented payload", async () => {
  const { calls, fetchImpl } = recorder(200);
  const client = new IndexNowClient(new IndexNowOptions({ key: KEY }), fetchImpl);

  const result = await client.submit(["https://shop.example/one", "https://shop.example/two"]);

  assert.equal(result.statusCode, IndexNowStatus.Ok);
  assert.equal(result.accepted, true);
  assert.equal(result.urlCount, 2);
  assert.equal(result.batches.length, 1);
  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, DEFAULT_ENDPOINT);
  assert.equal(calls[0].init.method, "POST");
  assert.equal(calls[0].init.headers["Content-Type"], "application/json; charset=utf-8");

  const payload = JSON.parse(calls[0].init.body);
  assert.equal(payload.host, "shop.example");
  assert.equal(payload.key, KEY);
  assert.deepEqual(payload.urlList, ["https://shop.example/one", "https://shop.example/two"]);
  assert.equal(payload.keyLocation, undefined);
});

test("maps a 429 without throwing and sends the key location and host override", async () => {
  const throttled = recorder(429, "Too many requests");
  const options = new IndexNowOptions({
    key: KEY,
    keyLocation: `https://shop.example/${KEY}.txt`,
    host: "shop.example",
  });

  const result = await new IndexNowClient(options, throttled.fetchImpl).submit(["https://shop.example/one"]);

  assert.equal(result.statusCode, IndexNowStatus.TooManyRequests);
  assert.equal(result.accepted, false);
  assert.equal(result.batches[0].httpStatusCode, 429);
  assert.equal(result.batches[0].message, "Too many requests");

  const override = recorder(200);
  await new IndexNowClient(options, override.fetchImpl).submit(["https://shop.example/one"]);
  const payload = JSON.parse(override.calls[0].init.body);
  assert.equal(payload.host, "shop.example");
  assert.equal(payload.keyLocation, `https://shop.example/${KEY}.txt`);
});

test("splits at the protocol limit", async () => {
  const { calls, fetchImpl } = recorder(200);
  const urls = Array.from({ length: MAX_URLS_PER_CALL + 1 }, (_, index) => `https://shop.example/page-${index}`);

  const result = await new IndexNowClient(new IndexNowOptions({ key: KEY }), fetchImpl).submit(urls);

  assert.equal(result.batches.length, 2);
  assert.equal(result.batches[0].count, MAX_URLS_PER_CALL);
  assert.equal(result.batches[1].count, 1);
  assert.equal(result.urlCount, MAX_URLS_PER_CALL + 1);
  assert.equal(result.accepted, true);
  assert.equal(calls.length, 2);
});

test("reports transport failures as a network error", async () => {
  const failing = async () => {
    throw new Error("The endpoint is unreachable.");
  };

  const result = await new IndexNowClient(new IndexNowOptions({ key: KEY }), failing).submit(["https://shop.example/one"]);

  assert.equal(result.statusCode, IndexNowStatus.NetworkError);
  assert.equal(result.accepted, false);
  assert.equal(result.batches[0].httpStatusCode, 0);
  assert.match(result.message, /unreachable/);
});

test("rejects relative URLs without a request and skips an empty list", async () => {
  const { calls, fetchImpl } = recorder(200);
  const client = new IndexNowClient(new IndexNowOptions({ key: KEY }), fetchImpl);

  const relative = await client.submit(["/relative"]);
  const empty = await client.submit([]);

  assert.equal(relative.statusCode, IndexNowStatus.BadRequest);
  assert.equal(calls.length, 0);
  assert.equal(empty.accepted, false);
  assert.equal(empty.batches.length, 0);
});

test("submits to IndexNow, Bing and Yandex in one call", async () => {
  const { calls, fetchImpl } = recorder(202);
  const client = new IndexNowClient(new IndexNowOptions({ key: KEY }), fetchImpl);

  const answers = await client.submitToEngines(["https://shop.example/one"]);

  assert.equal(answers.length, 3);
  assert.deepEqual(calls.map((call) => call.url), [DEFAULT_ENDPOINT, BING_ENDPOINT, YANDEX_ENDPOINT]);
  assert.deepEqual(answers.map((answer) => answer.engine), ["indexnow", "bing", "yandex"]);
  assert.ok(answers.every((answer) => answer.accepted));
  assert.equal(INDEXNOW_ENGINES.length, 3);
});

test("a fetch runtime can serve the key file", async () => {
  const request = new Request(`https://shop.example/${KEY}.txt`);
  const response = handleIndexNowKey(request, KEY);

  assert.equal(response.status, 200);
  assert.match(response.headers.get("content-type"), /text\/plain/);
  assert.equal(await response.text(), `${KEY}\n`);
  assert.equal(handleIndexNowKey(new Request("https://shop.example/pricing"), KEY), null);

  const handler = createIndexNowKeyWebHandler({ key: KEY });
  assert.equal(await handler(request).text(), `${KEY}\n`);
});

test("express middleware serves the key file and calls next elsewhere", () => {
  const handler = createIndexNowKeyHandler({ key: KEY });
  const headers = {};
  const sent = [];
  let nextCalls = 0;
  const response = {
    setHeader(name, value) {
      headers[name.toLowerCase()] = value;
    },
    send(value) {
      sent.push(value);
    },
  };

  handler({ path: `/${KEY}.txt` }, response, () => {
    nextCalls += 1;
  });
  handler({ path: "/pricing" }, response, () => {
    nextCalls += 1;
  });

  assert.deepEqual(sent, [`${KEY}\n`]);
  assert.equal(headers["content-type"], "text/plain; charset=utf-8");
  assert.equal(nextCalls, 1);
});

test("key file, key generation and validation follow the protocol", () => {
  assert.equal(keyFileContent(KEY), `${KEY}\n`);
  assert.throws(() => keyFileContent("short"), TypeError);
  assert.throws(() => keyFileContent("has_a_underscore"), TypeError);

  const created = createKey();
  assert.equal(created.length, 32);
  assert.equal(isValidKey(created), true);
  assert.throws(() => createKey(7), RangeError);
  assert.throws(() => createKey(129), RangeError);

  assert.equal(isValidKey(undefined), false);
  assert.equal(isValidKey("   "), false);
  assert.equal(isValidKey("abcdefgh"), true);
  assert.equal(isValidKey("ABCDEFGH"), true);
  assert.equal(isValidKey("ab"), false);
});

test("options reject a bad configuration", () => {
  assert.throws(() => new IndexNowOptions({ key: "short" }).validate(), TypeError);
  assert.throws(() => new IndexNowOptions({ key: KEY, endpoint: "/indexnow" }).validate(), TypeError);
  assert.throws(() => new IndexNowOptions({ key: KEY, keyLocation: "key.txt" }).validate(), TypeError);
  assert.throws(() => new IndexNowOptions({ key: KEY, host: "https://shop.example/" }).validate(), TypeError);
  assert.throws(() => new IndexNowClient(new IndexNowOptions({ key: "short" }), async () => ({})), TypeError);
  assert.equal(resolveHost("https://Shop.Example/one").includes("shop.example"), true);
});

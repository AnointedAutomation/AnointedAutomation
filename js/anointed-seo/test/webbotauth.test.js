// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { generateKeyPairSync, sign as cryptoSign } from "node:crypto";
import { createServer } from "node:net";
import { resetLogger, setLogger } from "../src/log.js";
import {
  WebBotAuthNonceGuard,
  WebBotAuthRequest,
  WebBotAuthStatus,
  WebBotAuthSignatureCheck,
  WebBotAuthVerifier,
  WebCryptoWebBotAuthSignatureVerifier,
  HttpWebBotAuthKeyDirectoryClient,
  buildSignatureBase,
  parseSignatureInput,
} from "../src/webbotauth.js";

const AGENT = "https://agent.example";
const TARGET = "https://shop.example/pricing?plan=pro";
const KEY_ID = "key-1";

function nowSeconds() {
  return Math.floor(Date.now() / 1000);
}

function ecKey() {
  const { privateKey, publicKey } = generateKeyPairSync("ec", { namedCurve: "P-256" });
  return { privateKey, jwk: { ...publicKey.export({ format: "jwk" }), kid: KEY_ID, alg: "ecdsa-p256-sha256" } };
}

function edKey() {
  const { privateKey, publicKey } = generateKeyPairSync("ed25519");
  return { privateKey, jwk: { ...publicKey.export({ format: "jwk" }), kid: KEY_ID, alg: "ed25519" } };
}

function signBytes(privateKey, data, algorithm) {
  if (algorithm === "ed25519") {
    return cryptoSign(null, data, privateKey);
  }
  return cryptoSign("sha256", data, { key: privateKey, dsaEncoding: "ieee-p1363" });
}

function signRequest({
  privateKey,
  kid = KEY_ID,
  targetUri = TARGET,
  created = nowSeconds(),
  nonce = null,
  expires = null,
  components = ["@authority", "@target-uri", "signature-agent"],
  agent = AGENT,
  algorithm = "ecdsa-p256-sha256",
  tag = "web-bot-auth",
} = {}) {
  const inner = `(${components.map((component) => `"${component}"`).join(" ")})`;
  let params = `;created=${created};keyid="${kid}"`;
  if (algorithm) {
    params += `;alg="${algorithm}"`;
  }
  if (tag) {
    params += `;tag="${tag}"`;
  }
  if (nonce) {
    params += `;nonce="${nonce}"`;
  }
  if (expires !== null) {
    params += `;expires=${expires}`;
  }
  const signatureInput = `sig1=${inner}${params}`;
  const headers = { "Signature-Agent": `"${agent}"`, "Signature-Input": signatureInput };
  const request = new WebBotAuthRequest("GET", targetUri, headers);
  const input = parseSignatureInput(signatureInput)[0];
  const signature = signBytes(privateKey, buildSignatureBase(request, input), algorithm);
  headers.Signature = `sig1=:${signature.toString("base64")}:`;
  return new WebBotAuthRequest("GET", targetUri, headers);
}

function directory(jwk) {
  return { get: async (agent) => (jwk ? { agent, keys: [jwk] } : null) };
}

test("a signed request verifies", async () => {
  const { privateKey, jwk } = ecKey();
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signRequest({ privateKey }));
  assert.equal(result.verified, true, result.reason);
  assert.equal(result.status, WebBotAuthStatus.Verified);
  assert.equal(result.keyId, KEY_ID);
  assert.equal(result.agent, AGENT);
});

test("tampering with the target fails", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey });
  const tampered = new WebBotAuthRequest("GET", "https://shop.example/other", signed.headers);
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(tampered);
  assert.equal(result.verified, false);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
});

test("a signature without @authority coverage is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, components: ["@target-uri", "signature-agent"] });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /@authority/);
});

test("a signature without @target-uri coverage is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, components: ["@authority", "signature-agent"] });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /@target-uri/);
});

test("a signature without the web-bot-auth tag is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, tag: null });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /web-bot-auth/);
});

test("a stale signature is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, created: nowSeconds() - 3600 });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /older/i);
});

test("an unknown key id is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, kid: "other-key" });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /other-key/);
});

test("an unsigned request is reported", async () => {
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(null) });
  const result = await verifier.verify(new WebBotAuthRequest("GET", TARGET, {}));
  assert.equal(result.status, WebBotAuthStatus.Unsigned);
  assert.equal(result.verified, false);
});

test("a missing directory is reported", async () => {
  const { privateKey } = ecKey();
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(null) });
  const result = await verifier.verify(signRequest({ privateKey }));
  assert.equal(result.status, WebBotAuthStatus.DirectoryUnavailable);
});

test("an http Signature-Agent is rejected when https is required", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, agent: "http://agent.example" });
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signed);
  assert.equal(result.status, WebBotAuthStatus.Malformed);
  assert.match(result.reason, /https/i);
});

test("Ed25519 verifies through WebCrypto", async () => {
  const { privateKey, jwk } = edKey();
  const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });
  const result = await verifier.verify(signRequest({ privateKey, algorithm: "ed25519" }));
  assert.equal(result.verified, true, result.reason);
});

test("a replayed nonce is rejected", async () => {
  const { privateKey, jwk } = ecKey();
  const signed = signRequest({ privateKey, nonce: "same-nonce" });
  const verifier = new WebBotAuthVerifier({
    directoryClient: directory(jwk),
    options: { replayGuardEnabled: true },
    nonces: new WebBotAuthNonceGuard({ capacity: 100 }),
  });
  const first = await verifier.verify(signed);
  const second = await verifier.verify(signed);
  assert.equal(first.verified, true, first.reason);
  assert.equal(second.status, WebBotAuthStatus.InvalidSignature);
  assert.match(second.reason, /replay/i);
});

test("the signature base uses the RFC 9421 layout", () => {
  const input = parseSignatureInput('sig1=("@authority" "@target-uri");created=1700000000;keyid="k"')[0];
  const request = new WebBotAuthRequest("GET", TARGET, {});
  const base = new TextDecoder().decode(buildSignatureBase(request, input));
  assert.equal(
    base,
    '"@authority": shop.example\n' +
      '"@target-uri": https://shop.example/pricing?plan=pro\n' +
      '"@signature-params": ("@authority" "@target-uri");created=1700000000;keyid="k"',
  );
});

test("the directory client fetches, parses and caches", async () => {
  const { jwk } = ecKey();
  let calls = 0;
  let lastUrl = null;
  const client = new HttpWebBotAuthKeyDirectoryClient({
    fetchImpl: async (url) => {
      calls++;
      lastUrl = url;
      return { ok: true, text: async () => JSON.stringify({ keys: [jwk] }) };
    },
    resolveHost: async () => ["93.184.216.34"],
  });
  const first = await client.get(AGENT);
  const second = await client.get(AGENT);
  assert.equal(first.keys.length, 1);
  assert.equal(first.keys[0].kid, KEY_ID);
  assert.equal(second.keys.length, 1);
  assert.equal(calls, 1);
  assert.equal(client.cacheCount, 1);
  assert.equal(lastUrl, `${AGENT}/.well-known/http-message-signatures-directory`);
  assert.equal(client.lastFailure, null);
});

test("the directory client refuses a private agent origin", async () => {
  let calls = 0;
  const client = new HttpWebBotAuthKeyDirectoryClient({
    fetchImpl: async () => {
      calls += 1;
      return new Response("{\"keys\":[]}", { status: 200 });
    },
    resolveHost: async () => ["93.184.216.34"],
  });

  const keys = await client.get("https://127.0.0.1");

  assert.equal(keys, null);
  assert.equal(calls, 0);
  assert.match(client.lastFailure, /public/);
});

test("the directory client treats a resolver failure as blocked", async () => {
  let calls = 0;
  const client = new HttpWebBotAuthKeyDirectoryClient({
    fetchImpl: async () => {
      calls += 1;
      return new Response("{\"keys\":[]}", { status: 200 });
    },
    resolveHost: async () => {
      throw new Error("resolver down");
    },
  });

  const keys = await client.get(AGENT);

  assert.equal(keys, null);
  assert.equal(calls, 0);
  assert.match(client.lastFailure, /could not be resolved/);
});

test("an unreachable key directory logs a warning", async () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  try {
    const failure = new Error("connect ECONNREFUSED");
    const client = new HttpWebBotAuthKeyDirectoryClient({
      fetchImpl: async () => {
        throw failure;
      },
      resolveHost: async () => ["93.184.216.34"],
    });

    const keys = await client.get(AGENT);

    assert.equal(keys, null);
    assert.equal(lines.length, 1);
    assert.equal(lines[0].level, "warning");
    assert.match(lines[0].message, /agent\.example/);
    assert.equal(lines[0].cause, failure);
  } finally {
    resetLogger();
  }
});

test("a Signature-Agent that is not a URI is logged once, by verify", async () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  try {
    const { privateKey, jwk } = ecKey();
    const signed = signRequest({ privateKey });
    const headers = { ...signed.headers, "Signature-Agent": "not a uri" };
    const verifier = new WebBotAuthVerifier({ directoryClient: directory(jwk) });

    const result = await verifier.verify(new WebBotAuthRequest("GET", TARGET, headers));

    assert.equal(result.status, WebBotAuthStatus.Malformed);
    assert.equal(lines.length, 1);
    assert.equal(lines[0].level, "warning");
    assert.equal(lines[0].id, "webbotauth.WebBotAuthVerifier.verify");
  } finally {
    resetLogger();
  }
});

test("a key that cannot be imported is logged with its kid only when it has one", async () => {
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  try {
    const verifier = new WebCryptoWebBotAuthSignatureVerifier();
    const broken = { kty: "EC", crv: "P-256", x: "AA", y: "AA" };

    const withKid = await verifier.verify("ecdsa-p256-sha256", { ...broken, kid: "k-7" }, new Uint8Array([1]), new Uint8Array([2]));
    const withoutKid = await verifier.verify("ecdsa-p256-sha256", broken, new Uint8Array([1]), new Uint8Array([2]));

    assert.equal(withKid, WebBotAuthSignatureCheck.Invalid);
    assert.equal(withoutKid, WebBotAuthSignatureCheck.Invalid);
    assert.equal(lines.length, 2);
    assert.match(lines[0].message, /The key k-7 could not be imported/);
    assert.match(lines[1].message, /The key could not be imported/);
    assert.doesNotMatch(lines[1].message, /no kid|undefined/);
  } finally {
    resetLogger();
  }
});

test("the directory client refuses a redirect", async () => {
  const client = new HttpWebBotAuthKeyDirectoryClient({
    fetchImpl: async () => new Response(null, { status: 302, headers: { location: "https://evil.example/" } }),
    resolveHost: async () => ["93.184.216.34"],
  });

  const keys = await client.get(AGENT);

  assert.equal(keys, null);
  assert.match(client.lastFailure, /redirect/);
});

test("the directory client reads a body only up to its limit", async () => {
  const client = new HttpWebBotAuthKeyDirectoryClient({
    fetchImpl: async () => new Response("x".repeat(100), { status: 200 }),
    resolveHost: async () => ["93.184.216.34"],
    options: { maxKeyDirectoryBytes: 10 },
  });

  const keys = await client.get(AGENT);

  assert.equal(keys, null);
  assert.match(client.lastFailure, /larger than 10 bytes/);
});

test("a far-future expires does not pin a nonce past what the verifier accepts", async () => {
  const { privateKey, jwk } = ecKey();
  let now = Date.now();
  const clock = () => now;
  const nonces = new WebBotAuthNonceGuard({ capacity: 2, clock });
  const verifier = new WebBotAuthVerifier({
    directoryClient: directory(jwk),
    options: { replayGuardEnabled: true },
    nonces,
    clock,
  });
  const farFuture = 4102444800;

  const first = await verifier.verify(signRequest({ privateKey, nonce: "n1", expires: farFuture, created: Math.floor(now / 1000) }));
  const second = await verifier.verify(signRequest({ privateKey, nonce: "n2", expires: farFuture, created: Math.floor(now / 1000) }));
  assert.equal(first.verified, true, first.reason);
  assert.equal(second.verified, true, second.reason);
  assert.equal(nonces.count, 2);

  now += 11 * 60 * 1000;
  const later = await verifier.verify(signRequest({ privateKey, nonce: "n3", expires: farFuture, created: Math.floor(now / 1000) }));

  assert.equal(later.verified, true, later.reason);
  assert.ok(nonces.count <= 2);
});

test("the same nonce from two agents or two keys is not a replay", async () => {
  const one = ecKey();
  const other = ecKey();
  other.jwk.kid = "key-2";
  const nonces = new WebBotAuthNonceGuard({ capacity: 100 });
  const keyed = {
    get: async (agent) => ({ agent, keys: [one.jwk, other.jwk] }),
  };
  const verifier = new WebBotAuthVerifier({
    directoryClient: keyed,
    options: { replayGuardEnabled: true },
    nonces,
  });

  const a = await verifier.verify(signRequest({ privateKey: one.privateKey, nonce: "shared" }));
  const b = await verifier.verify(signRequest({ privateKey: one.privateKey, nonce: "shared", agent: "https://other.example" }));
  const c = await verifier.verify(signRequest({ privateKey: other.privateKey, kid: "key-2", nonce: "shared" }));
  const replay = await verifier.verify(signRequest({ privateKey: one.privateKey, nonce: "shared" }));

  assert.equal(a.verified, true, a.reason);
  assert.equal(b.verified, true, b.reason);
  assert.equal(c.verified, true, c.reason);
  assert.equal(replay.verified, false);
  assert.equal(nonces.count, 3);
});

test("the default transport refuses a host that rebinds to a private address after the check", async () => {
  let connections = 0;
  const server = createServer((socket) => {
    connections += 1;
    socket.destroy();
  });
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const { port } = server.address();
  let lookups = 0;
  const client = new HttpWebBotAuthKeyDirectoryClient({
    resolveHost: async () => {
      lookups += 1;
      return lookups === 1 ? ["93.184.216.34"] : ["127.0.0.1"];
    },
  });
  try {
    const keys = await client.get(`https://rebind.example:${port}`);

    assert.equal(keys, null);
    assert.ok(lookups >= 2, "the connect lookup resolved again through the guarded resolver");
    assert.equal(connections, 0, "the private address was never connected to");
    assert.match(client.lastFailure, /non-public address/);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});

test("a signature verifier that throws is reported with its error message", async () => {
  const { privateKey, jwk } = ecKey();
  const verifier = new WebBotAuthVerifier({
    directoryClient: directory(jwk),
    signatureVerifiers: [{ verify: async () => { throw new Error("crypto backend offline"); } }],
  });

  const result = await verifier.verify(signRequest({ privateKey }));

  assert.equal(result.verified, false);
  assert.equal(result.status, WebBotAuthStatus.InvalidSignature);
  assert.match(result.reason, /crypto backend offline/);
});

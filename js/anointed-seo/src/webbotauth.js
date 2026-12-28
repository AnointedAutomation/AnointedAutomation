// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Web Bot Auth for Node 20+: verify HTTP Message Signatures (RFC 9421 structure) from automated
 * agents the way the IETF Web Bot Auth draft describes. The Signature-Agent header names the agent's origin, the
 * agent's published key directory supplies the public key, and the signature must cover @authority and @target-uri.
 *
 * Unlike the .NET build this one verifies Ed25519 (the algorithm the draft prefers) through WebCrypto, as well as
 * ES256/ES384 and RS256/PS256/PS512.
 */

import { createGuardedFetch, isBlockedAddress, isBlockedHostName } from "./host-guard.js";
import { logWarning } from "./log.js";

const encoder = new TextEncoder();

/** Outcome of a verification. "None" is the undetermined value and is never returned. */
export const WebBotAuthStatus = Object.freeze({
  None: "None",
  Verified: "Verified",
  Unsigned: "Unsigned",
  InvalidSignature: "InvalidSignature",
  UnsupportedAlgorithm: "UnsupportedAlgorithm",
  DirectoryUnavailable: "DirectoryUnavailable",
  Malformed: "Malformed",
});

/** The result of one verification. */
export class WebBotAuthResult {
  #status;
  #reason;

  constructor(status, reason, keyId, agent) {
    this.#status = status;
    this.#reason = reason;
    this.keyId = keyId;
    this.agent = agent;
  }

  get status() {
    return this.#status;
  }

  get reason() {
    return this.#reason;
  }

  get verified() {
    return this.#status === WebBotAuthStatus.Verified;
  }

  static ok(keyId, agent) {
    return new WebBotAuthResult(WebBotAuthStatus.Verified, `Signature verified with key '${keyId}'.`, keyId, agent);
  }

  static unsigned(reason) {
    return new WebBotAuthResult(WebBotAuthStatus.Unsigned, reason, null, null);
  }

  static invalid(reason, keyId = null, agent = null) {
    return new WebBotAuthResult(WebBotAuthStatus.InvalidSignature, reason, keyId, agent);
  }

  static unsupported(reason, keyId = null, agent = null) {
    return new WebBotAuthResult(WebBotAuthStatus.UnsupportedAlgorithm, reason, keyId, agent);
  }

  static directoryUnavailable(reason, agent = null) {
    return new WebBotAuthResult(WebBotAuthStatus.DirectoryUnavailable, reason, null, agent);
  }

  static malformed(reason, agent = null) {
    return new WebBotAuthResult(WebBotAuthStatus.Malformed, reason, null, agent);
  }

  toString() {
    return `${this.#status}: ${this.#reason}`;
  }
}

/** A transport-neutral request to verify: method, absolute target URI and headers. */
export class WebBotAuthRequest {
  constructor(method, targetUri, headers) {
    if (typeof method !== "string" || method.trim() === "") {
      throw new TypeError("A request needs a method.");
    }
    if (typeof targetUri !== "string" || targetUri.trim() === "") {
      throw new TypeError("A request needs a target URI.");
    }
    this.method = method;
    this.targetUri = targetUri;
    this.headers = headers ?? {};
  }

  /** Reads one header case-insensitively, or undefined. */
  header(name) {
    return readHeader(this.headers, name);
  }
}

function readHeader(headers, name) {
  if (!headers) {
    return undefined;
  }
  if (typeof headers.get === "function") {
    const value = headers.get(name);
    return value === null ? undefined : value;
  }
  const wanted = name.toLowerCase();
  for (const key of Object.keys(headers)) {
    if (key.toLowerCase() === wanted) {
      return headers[key];
    }
  }
  for (const [key, value] of Object.entries(headers)) {
    if (key.toLowerCase() === wanted) {
      return Array.isArray(value) ? value.join(", ") : value;
    }
  }
  return undefined;
}

/* ---------------------------------------------------------------------------------------------------------- */
/* Parsing                                                                                                    */
/* ---------------------------------------------------------------------------------------------------------- */

/** Splits a value on the predicate, tracking quote state and, when asked, parenthesis depth. */
function splitOnDelimiter(value, predicate, trackDepth = false) {
  const items = [];
  let start = 0;
  let depth = 0;
  let inQuote = false;
  for (let i = 0; i < value.length; i++) {
    const current = value[i];
    if (inQuote) {
      if (current === "\\") {
        i++;
      } else if (current === '"') {
        inQuote = false;
      }
      continue;
    }
    if (current === '"') {
      inQuote = true;
      continue;
    }
    const nextDepth = trackDepth ? depthAfter(current, depth) : depth;
    if (nextDepth !== depth) {
      depth = nextDepth;
      continue;
    }
    if (predicate(current, depth)) {
      items.push(value.slice(start, i));
      start = i + 1;
    }
  }
  items.push(value.slice(start));
  return items;
}

/** Returns the parenthesis depth after one character. */
function depthAfter(current, depth) {
  if (current === "(") {
    return depth + 1;
  }
  if (current === ")") {
    return depth - 1;
  }
  return depth;
}

function splitTopLevel(value) {
  return splitOnDelimiter(value, (current, depth) => current === "," && depth === 0, true);
}

function splitParameters(value) {
  return splitOnDelimiter(value, (current) => current === ";");
}

function splitInnerList(inner) {
  return splitOnDelimiter(inner, (current) => current === " " || current === "\t");
}

function findClosingQuote(value) {
  for (let i = 1; i < value.length; i++) {
    if (value[i] === "\\") {
      i++;
      continue;
    }
    if (value[i] === '"') {
      return i;
    }
  }
  return -1;
}

function findClosingParenthesis(value) {
  let inQuote = false;
  for (let i = 1; i < value.length; i++) {
    const current = value[i];
    if (current === "\\" && inQuote) {
      i++;
      continue;
    }
    if (current === '"') {
      inQuote = !inQuote;
      continue;
    }
    if (!inQuote && current === ")") {
      return i;
    }
  }
  return -1;
}

function unquote(quoted) {
  return quoted.slice(1, -1).replaceAll('\\"', '"').replaceAll("\\\\", "\\");
}

function parseParameters(parameters) {
  const parsed = new Map();
  if (!parameters || parameters.trim() === "") {
    return parsed;
  }
  for (const part of splitParameters(parameters.trim().replace(/^;/, ""))) {
    const item = part.trim();
    if (item === "") {
      continue;
    }
    const equals = item.indexOf("=");
    if (equals < 0) {
      parsed.set(item.toLowerCase(), "");
      continue;
    }
    const name = item.slice(0, equals).trim().toLowerCase();
    let value = item.slice(equals + 1).trim();
    if (value.length >= 2 && value[0] === '"' && value.at(-1) === '"') {
      value = unquote(value);
    }
    parsed.set(name, value);
  }
  return parsed;
}

/** One parsed signature from Signature-Input. */
export class WebBotAuthSignatureInput {
  constructor(label, components, parameters, rawValue) {
    this.label = label;
    this.components = components;
    this.parameters = parameters;
    this.rawValue = rawValue;
  }

  parameter(name) {
    return this.parameters.get(name.toLowerCase());
  }

  covers(name) {
    return this.components.some((component) => componentName(component).toLowerCase() === name.toLowerCase());
  }
}

/** Strips quotes and parameters from a component identifier. */
export function componentName(component) {
  let value = component.trim();
  if (value.startsWith('"')) {
    const close = findClosingQuote(value);
    if (close > 0) {
      value = unquote(value.slice(0, close + 1));
    }
  }
  const semicolon = value.indexOf(";");
  return (semicolon < 0 ? value : value.slice(0, semicolon)).trim();
}

/** Parses one Signature-Input item into a WebBotAuthSignatureInput. */
function parseSignatureInputItem(rawValue) {
  const equals = rawValue.indexOf("=");
  if (equals <= 0) {
    throw new Error("Signature-Input item has no label.");
  }
  const label = rawValue.slice(0, equals).trim();
  const value = rawValue.slice(equals + 1).trim();
  if (label === "" || value === "" || value[0] !== "(") {
    throw new Error(`Signature-Input item '${label}' has no inner list.`);
  }
  const close = findClosingParenthesis(value);
  if (close < 0) {
    throw new Error(`Signature-Input item '${label}' has an unterminated inner list.`);
  }
  const components = parseSignatureComponents(value.slice(1, close));
  if (components.length === 0) {
    throw new Error(`Signature-Input item '${label}' covers no components.`);
  }
  return new WebBotAuthSignatureInput(label, components, parseParameters(value.slice(close + 1)), value);
}

/** Parses the inner components of a Signature-Input item, verifying each is a quoted string. */
function parseSignatureComponents(inner) {
  const components = [];
  for (const component of splitInnerList(inner)) {
    const trimmed = component.trim();
    if (trimmed === "") {
      continue;
    }
    const closeQuote = trimmed[0] === '"' ? findClosingQuote(trimmed) : -1;
    if (closeQuote < 1 || (closeQuote + 1 < trimmed.length && trimmed[closeQuote + 1] !== ";")) {
      throw new Error(`Signature-Input component '${trimmed}' is not a quoted string.`);
    }
    // Keep the identifier exactly as written: the signature base must reproduce it byte for byte.
    components.push(trimmed);
  }
  return components;
}

/** Parses Signature-Input into its labelled signatures. */
export function parseSignatureInput(header) {
  if (!header || header.trim() === "") {
    throw new Error("Signature-Input is empty.");
  }
  const inputs = [];
  for (const item of splitTopLevel(header)) {
    inputs.push(parseSignatureInputItem(item));
  }
  if (inputs.length === 0) {
    throw new Error("Signature-Input names no signature.");
  }
  return inputs;
}

/** Parses Signature into a label to bytes map. */
export function parseSignatures(header) {
  if (!header || header.trim() === "") {
    throw new Error("Signature is empty.");
  }
  const signatures = new Map();
  for (const item of splitTopLevel(header)) {
    const equals = item.indexOf("=");
    if (equals <= 0) {
      throw new Error("Signature item has no label.");
    }
    const label = item.slice(0, equals).trim();
    const value = item.slice(equals + 1).trim();
    if (value.length < 2 || value[0] !== ":" || value.at(-1) !== ":") {
      throw new Error(`Signature '${label}' is not a byte sequence.`);
    }
    signatures.set(label, base64ToBytes(value.slice(1, -1)));
  }
  if (signatures.size === 0) {
    throw new Error("Signature names no signature.");
  }
  return signatures;
}

/** Reads Signature-Agent (a structured-field string or a bare URL) as an origin. */
export function parseSignatureAgent(header) {
  if (!header || header.trim() === "") {
    return null;
  }
  let value = header.trim();
  const comma = value.indexOf(",");
  if (comma >= 0) {
    value = value.slice(0, comma).trim();
  }
  if (value.length >= 2 && value[0] === '"' && value.at(-1) === '"') {
    value = unquote(value);
  }
  // No catch here: WebBotAuthVerifier.verify decides the outcome and logs the rejection once.
  if (!URL.canParse(value)) {
    throw new Error("Signature-Agent is not an absolute http(s) URI.");
  }
  const url = new URL(value);
  if (url.protocol !== "https:" && url.protocol !== "http:") {
    throw new Error("Signature-Agent is not an absolute http(s) URI.");
  }
  return url.origin;
}

/** Builds the RFC 9421 signature base for one signature input. */
export function buildSignatureBase(request, input) {
  // No catch here: WebBotAuthVerifier.verifyOne decides the outcome and logs the rejection once.
  if (!URL.canParse(request.targetUri)) {
    throw new Error("The target URI is not absolute.");
  }
  const target = new URL(request.targetUri);
  const lines = [];
  for (const component of input.components) {
    const name = componentName(component);
    let value;
    if (name.startsWith("@")) {
      value = derivedComponentValue(request, target, name);
    } else {
      value = headerField(request, name);
    }
    lines.push(`${component}: ${value}`);
  }
  lines.push(`"@signature-params": ${input.rawValue}`);
  return encoder.encode(lines.join("\n"));
}

/** Determines the value of a derived component from the request and target URI. */
function derivedComponentValue(request, target, name) {
  switch (name.toLowerCase()) {
    case "@authority":
      return target.host.toLowerCase();
    case "@target-uri":
      return request.targetUri;
    case "@method":
      return request.method;
    case "@path":
      return target.pathname || "/";
    case "@query":
      return target.search || "?";
    case "@scheme":
      return target.protocol.replace(":", "");
    case "@signature-agent":
      return derivedComponentAgent(request);
    default:
      throw new Error(`Unsupported derived component ${name}.`);
  }
}

/** Reads the Signature-Agent header value and trims surrounding whitespace. */
function derivedComponentAgent(request) {
  const agent = request.header("Signature-Agent");
  if (agent === undefined) {
    throw new Error("@signature-agent is covered but Signature-Agent is absent.");
  }
  return String(agent).trim();
}

function headerField(request, name) {
  const value = request.header(name);
  if (value === undefined) {
    throw new Error(`Covered header '${name}' is absent.`);
  }
  return String(value)
    .split(",")
    .map((part) => part.trim())
    .join(", ");
}

/* ---------------------------------------------------------------------------------------------------------- */
/* Crypto                                                                                                     */
/* ---------------------------------------------------------------------------------------------------------- */

function base64ToBytes(value) {
  const binary = atob(value);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes;
}

function base64UrlToBytes(value) {
  if (typeof value !== "string") {
    throw new Error("A base64url value is required.");
  }
  const padded = value.replaceAll("-", "+").replaceAll("_", "/");
  return base64ToBytes(padded + "=".repeat((4 - (padded.length % 4)) % 4));
}

/** Maps a JOSE or RFC 9421 algorithm name to one spelling. */
export function normalizeAlgorithm(algorithm) {
  if (!algorithm || algorithm.trim() === "") {
    return "";
  }
  const value = algorithm.trim().toLowerCase();
  switch (value) {
    case "ecdsa-p256-sha256":
      return "es256";
    case "ecdsa-p384-sha384":
      return "es384";
    case "ecdsa-p521-sha512":
      return "es512";
    case "ed25519":
    case "eddsa":
      return "ed25519";
    default:
      return value;
  }
}

/** What a signature verifier decided. */
export const WebBotAuthSignatureCheck = Object.freeze({
  None: "None",
  Valid: "Valid",
  Invalid: "Invalid",
  Unsupported: "Unsupported",
});

/**
 * Verifies signatures with WebCrypto: Ed25519, ES256/ES384/ES512, RS256/RS384/RS512 and PS256/PS384/PS512.
 * Register another verifier for an algorithm WebCrypto does not offer in the host runtime.
 */
/** Builds the WebCrypto import and verify parameters for one normalized algorithm, or null when unsupported. */
function webCryptoConfig(normalized, key) {
  const ec = {
    es256: ["P-256", "SHA-256"],
    es384: ["P-384", "SHA-384"],
    es512: ["P-521", "SHA-512"],
  }[normalized];
  if (ec) {
    const [crv, hash] = ec;
    const jwk = { kty: "EC", crv: key.crv ?? crv, x: key.x, y: key.y };
    return {
      jwk,
      importAlgorithm: { name: "ECDSA", namedCurve: jwk.crv },
      verifyAlgorithm: { name: "ECDSA", hash },
    };
  }
  if (normalized === "ed25519") {
    return {
      jwk: { kty: "OKP", crv: "Ed25519", x: key.x },
      importAlgorithm: { name: "Ed25519" },
      verifyAlgorithm: { name: "Ed25519" },
    };
  }
  if (normalized === "rs256" || normalized === "rs384" || normalized === "rs512") {
    const bits = normalized.slice(2);
    const jwk = { kty: "RSA", n: key.n, e: key.e };
    const importAlgorithm = { name: "RSASSA-PKCS1-v1_5", hash: `SHA-${bits}` };
    return { jwk, importAlgorithm, verifyAlgorithm: importAlgorithm };
  }
  if (normalized === "ps256" || normalized === "ps384" || normalized === "ps512") {
    const bits = normalized.slice(2);
    const jwk = { kty: "RSA", n: key.n, e: key.e };
    return {
      jwk,
      importAlgorithm: { name: "RSA-PSS", hash: `SHA-${bits}` },
      verifyAlgorithm: { name: "RSA-PSS", saltLength: Number(bits) / 8 },
    };
  }
  return null;
}

export class WebCryptoWebBotAuthSignatureVerifier {
  async verify(algorithm, key, signatureBase, signature) {
    const normalized = normalizeAlgorithm(algorithm);
    const subtle = globalThis.crypto?.subtle;
    if (!subtle) {
      throw new Error("WebCrypto is not available in this runtime.");
    }
    const config = webCryptoConfig(normalized, key);
    if (!config) {
      return WebBotAuthSignatureCheck.Unsupported;
    }
    const { jwk, importAlgorithm, verifyAlgorithm } = config;
    if (!jwk.x && !jwk.n) {
      return WebBotAuthSignatureCheck.Invalid;
    }
    // The key id comes from the published key (key.kid); the jwk built above carries no kid.
    const kidText = typeof key.kid === "string" ? ` ${key.kid}` : "";
    let cryptoKey;
    try {
      cryptoKey = await subtle.importKey("jwk", jwk, importAlgorithm, false, ["verify"]);
    } catch (error) {
      logWarning("webbotauth.WebCryptoWebBotAuthSignatureVerifier.verify", `The key${kidText} could not be imported, so the signature is invalid.`, error);
      return WebBotAuthSignatureCheck.Invalid;
    }
    try {
      const valid = await subtle.verify(verifyAlgorithm, cryptoKey, signature, signatureBase);
      return valid ? WebBotAuthSignatureCheck.Valid : WebBotAuthSignatureCheck.Invalid;
    } catch (error) {
      logWarning("webbotauth.WebCryptoWebBotAuthSignatureVerifier.verify", `The signature check for the key${kidText} failed to run, so the signature is invalid.`, error);
      return WebBotAuthSignatureCheck.Invalid;
    }
  }
}

/* ---------------------------------------------------------------------------------------------------------- */
/* Key directory                                                                                              */
/* ---------------------------------------------------------------------------------------------------------- */

/** Reads one JWK, reduced to what verification needs. */
export function keyFromJwk(jwk) {
  if (!jwk || typeof jwk !== "object" || typeof jwk.kty !== "string") {
    return null;
  }
  return {
    kty: jwk.kty,
    crv: jwk.crv,
    x: jwk.x,
    y: jwk.y,
    n: jwk.n,
    e: jwk.e,
    kid: jwk.kid,
    alg: jwk.alg,
  };
}

/** Parses a JWK Set body into a key set, or null. */
export function parseKeyDirectory(agent, json) {
  let document;
  try {
    document = typeof json === "string" ? JSON.parse(json) : json;
  } catch (error) {
    logWarning("webbotauth.parseKeyDirectory", `The key directory body of ${agent} is not valid JSON, so there is no key set.`, error);
    return null;
  }
  if (!document || !Array.isArray(document.keys)) {
    return null;
  }
  const keys = [];
  for (const entry of document.keys) {
    const key = keyFromJwk(entry);
    if (key) {
      keys.push(key);
    }
  }
  return keys.length === 0 ? null : { agent, keys };
}

/** Resolves a host through the system resolver. A runtime without node:dns fails closed. */
async function resolveHostWithDns(host) {
  const { lookup } = await import("node:dns/promises");
  const answers = await lookup(host, { all: true });
  return answers.map((answer) => answer.address);
}

/** Reads a response body as bytes up to limit, cancelling the stream as soon as it is exceeded. */
async function readBoundedBody(response, limit) {
  if (!response.body || typeof response.body.getReader !== "function") {
    const text = await response.text();
    const size = new TextEncoder().encode(text).length;
    if (size > limit) {
      throw new Error(`The key directory is larger than ${limit} bytes.`);
    }
    return text;
  }
  const reader = response.body.getReader();
  const chunks = [];
  let total = 0;
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) {
        break;
      }
      const chunk = value instanceof Uint8Array ? value : new Uint8Array(value);
      total += chunk.length;
      if (total > limit) {
        throw new Error(`The key directory is larger than ${limit} bytes.`);
      }
      chunks.push(chunk);
    }
  } finally {
    try {
      await reader.cancel();
    } catch (error) {
      logWarning("webbotauth.readBoundedBody", "The key directory stream could not be cancelled, so it is left to be released.", error);
      // The stream was already released.
    }
  }
  const bytes = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    bytes.set(chunk, offset);
    offset += chunk.length;
  }
  return new TextDecoder().decode(bytes);
}

/**
 * Default directory client: GETs `{agent}{keyDirectoryPath}` over HTTPS, reads a bounded body, parses the JWK Set
 * and caches it for keyDirectoryCacheFor. The origin is validated first: only an https origin whose literal or
 * resolved addresses are public is fetched. Redirects are refused, the body is read as a stream up to the limit and
 * the failure reason is kept in lastFailure.
 */
export class HttpWebBotAuthKeyDirectoryClient {
  #cache = new Map();

  constructor({ fetchImpl, options = {}, clock = () => Date.now(), resolveHost = resolveHostWithDns } = {}) {
    if (fetchImpl !== undefined && typeof fetchImpl !== "function") {
      throw new TypeError("fetchImpl must be a function.");
    }
    if (typeof resolveHost !== "function") {
      throw new TypeError("resolveHost must be a function.");
    }
    this.resolveHost = resolveHost;
    this.options = {
      keyDirectoryCacheFor: 3600000,
      maxCachedDirectories: 500,
      maxKeyDirectoryBytes: 262144,
      keyDirectoryPath: "/.well-known/http-message-signatures-directory",
      requireHttps: true,
      allowPrivateHosts: false,
      timeoutMs: 10000,
      ...options,
    };
    if (fetchImpl === undefined) {
      // The default transport connects through the guarded resolver, so the address that was validated is the
      // address that is connected to and a second DNS answer cannot rebind it to a private address.
      const resolve = (host) => this.resolveHost(host);
      const allowPrivateHosts = this.options.allowPrivateHosts === true;
      let pinned = null;
      this.fetchImpl = async (url, init) => {
        if (pinned === null) {
          pinned = await createGuardedFetch(resolve, allowPrivateHosts);
        }
        return pinned(url, init);
      };
    } else {
      this.fetchImpl = fetchImpl;
    }
    this.clock = clock;
    this.lastFailure = null;
  }

  get cacheCount() {
    return this.#cache.size;
  }

  async get(agent) {
    if (typeof agent !== "string" || agent.trim() === "") {
      throw new TypeError("An agent origin is required.");
    }
    const now = this.clock();
    const cached = this.#cache.get(agent);
    if (cached && cached.expires > now) {
      return cached.keySet;
    }

    const origin = this.#validateAgentOrExplain(agent);
    if (!origin) {
      return null;
    }

    if (!this.options.allowPrivateHosts) {
      const resolved = await this.#resolveHost(origin);
      if (!resolved) {
        return null;
      }
    }

    const url = `${origin.origin}${this.options.keyDirectoryPath}`;
    const response = await this.#fetchDirectory(url);
    if (!response) {
      return null;
    }

    const text = await this.#readDirectoryBody(response, url);
    if (text === null) {
      return null;
    }
    return this.#finishDirectory(agent, url, text, now);
  }

  #finishDirectory(agent, url, text, now) {
    const keySet = parseKeyDirectory(agent, text);
    if (!keySet) {
      this.#fail(`The key directory at ${url} is not a JWK Set with at least one key.`);
      return null;
    }
    this.lastFailure = null;
    this.remember(agent, keySet, now);
    return keySet;
  }

  async #resolveHost(origin) {
    let addresses;
    try {
      addresses = await this.resolveHost(origin.hostname.replace(/^\[|\]$/g, ""));
    } catch (error) {
      logWarning("webbotauth.HttpWebBotAuthKeyDirectoryClient.get", `The key directory host ${origin.hostname} could not be resolved, so no key set is returned.`, error);
      this.#fail(`The key directory host ${origin.hostname} could not be resolved: ${error.message}`);
      return false;
    }
    if (!Array.isArray(addresses) || addresses.length === 0) {
      this.#fail(`The key directory host ${origin.hostname} did not resolve to an address.`);
      return false;
    }
    if (addresses.some((address) => isBlockedAddress(address))) {
      this.#fail(`The key directory host ${origin.hostname} resolves to a non-public address.`);
      return false;
    }
    return true;
  }

  async #readDirectoryBody(response, url) {
    try {
      return await readBoundedBody(response, this.options.maxKeyDirectoryBytes);
    } catch (error) {
      logWarning("webbotauth.HttpWebBotAuthKeyDirectoryClient.get", `The key directory body from ${url} could not be read, so no key set is returned.`, error);
      this.#fail(error.message);
      return null;
    }
  }

  async #fetchDirectory(url) {
    let response;
    try {
      response = await this.fetchImpl(url, {
        headers: { accept: "application/json" },
        redirect: "manual",
        signal: AbortSignal.timeout(this.options.timeoutMs),
      });
    } catch (error) {
      logWarning("webbotauth.HttpWebBotAuthKeyDirectoryClient.get", `The key directory at ${url} could not be read, so no key set is returned.`, error);
      this.#fail(`The key directory at ${url} could not be read: ${error.message}`);
      return null;
    }
    if (!response) {
      this.#fail(`The key directory at ${url} returned no response.`);
      return null;
    }
    if (response.status >= 300 && response.status < 400) {
      this.#fail(`The key directory at ${url} answered a redirect, which is not followed.`);
      return null;
    }
    if (!response.ok) {
      this.#fail(`The key directory at ${url} answered ${response.status}.`);
      return null;
    }
    return response;
  }

  #validateAgent(agent) {
    // No catch here: get() decides the outcome and logs the rejection once.
    if (!URL.canParse(agent)) {
      throw new Error("The Signature-Agent origin is not an absolute URL.");
    }
    const parsed = new URL(agent);
    this.#validateAgentProtocol(parsed);
    this.#validateAgentShape(parsed);
    const host = parsed.hostname.replace(/^\[|\]$/g, "");
    this.#validateAgentHost(host);
    return parsed;
  }

  #validateAgentProtocol(parsed) {
    if (parsed.protocol !== "https:" && (parsed.protocol !== "http:" || this.options.requireHttps)) {
      throw new Error("The Signature-Agent origin must be an https origin.");
    }
  }

  #validateAgentShape(parsed) {
    if (parsed.username !== "" || parsed.password !== "" || parsed.search !== "" || parsed.hash !== "" || parsed.pathname !== "/") {
      throw new Error("The Signature-Agent origin must not carry credentials, a path, a query or a fragment.");
    }
  }

  #validateAgentHost(host) {
    if (host === "" || isBlockedHostName(host)) {
      throw new Error("The Signature-Agent origin is not a public host name.");
    }
    if (!this.options.allowPrivateHosts && isBlockedAddress(host)) {
      throw new Error("The Signature-Agent origin is not a public address.");
    }
  }

  #validateAgentOrExplain(agent) {
    try {
      return this.#validateAgent(agent);
    } catch (error) {
      logWarning("webbotauth.HttpWebBotAuthKeyDirectoryClient.get", `The key directory agent ${agent} is not valid, so no key set is returned.`, error);
      this.#fail(error.message);
      return null;
    }
  }

  #fail(message) {
    this.lastFailure = message;
  }

  remember(agent, keySet, now) {
    if (this.#cache.size >= this.options.maxCachedDirectories && !this.#cache.has(agent)) {
      let oldest = null;
      let oldestExpiry = Number.POSITIVE_INFINITY;
      for (const [key, entry] of this.#cache) {
        if (entry.expires < oldestExpiry) {
          oldestExpiry = entry.expires;
          oldest = key;
        }
      }
      if (oldest !== null) {
        this.#cache.delete(oldest);
      }
      if (this.#cache.size >= this.options.maxCachedDirectories) {
        return;
      }
    }
    this.#cache.set(agent, { expires: now + this.options.keyDirectoryCacheFor, keySet });
  }
}

/* ---------------------------------------------------------------------------------------------------------- */
/* Nonce guard                                                                                                */
/* ---------------------------------------------------------------------------------------------------------- */

/** Remembers nonces for as long as their signature could be replayed. Bounded; fails closed when full. */
export class WebBotAuthNonceGuard {
  #seen = new Map();
  #nextSweep = 0;

  constructor({ capacity = 10000, clock = () => Date.now() } = {}) {
    if (!Number.isInteger(capacity) || capacity < 1) {
      throw new RangeError("The nonce capacity must be a positive integer.");
    }
    this.capacity = capacity;
    this.clock = clock;
  }

  get count() {
    return this.#seen.size;
  }

  tryAccept(nonce, expiresAt) {
    if (typeof nonce !== "string" || nonce.trim() === "") {
      throw new TypeError("A nonce is required.");
    }
    const now = this.clock();
    const existing = this.#seen.get(nonce);
    if (existing !== undefined && existing > now) {
      return false;
    }
    if (existing !== undefined) {
      this.#seen.delete(nonce);
    }
    this.sweep(now);
    if (this.#seen.size >= this.capacity) {
      return false;
    }
    this.#seen.set(nonce, Math.max(expiresAt, now));
    return true;
  }

  sweep(now) {
    if (this.#seen.size < this.capacity || now < this.#nextSweep) {
      return;
    }
    this.#nextSweep = now + 60000;
    for (const [key, expires] of this.#seen) {
      if (expires <= now) {
        this.#seen.delete(key);
      }
    }
  }
}

/* ---------------------------------------------------------------------------------------------------------- */
/* Verifier                                                                                                   */
/* ---------------------------------------------------------------------------------------------------------- */

const REQUIRED_COMPONENTS = ["@authority", "@target-uri"];

function defaults(options) {
  return {
    clockSkewMs: 300000,
    maxSignatureAgeMs: 300000,
    requireHttps: true,
    replayGuardEnabled: false,
    ...options,
  };
}

/** Verifies Web Bot Auth signed requests. Mirrors AnointedAutomation.APIMiddlewares' WebBotAuthVerifier. */
export class WebBotAuthVerifier {
  constructor({ directoryClient, signatureVerifiers = [new WebCryptoWebBotAuthSignatureVerifier()], options = {}, nonces = null, clock = () => Date.now() } = {}) {
    if (!directoryClient || typeof directoryClient.get !== "function") {
      throw new TypeError("A directory client is required.");
    }
    if (!Array.isArray(signatureVerifiers) || signatureVerifiers.length === 0) {
      throw new TypeError("At least one signature verifier is required.");
    }
    this.directoryClient = directoryClient;
    this.signatureVerifiers = signatureVerifiers;
    this.options = defaults(options);
    this.nonces = nonces;
    this.clock = clock;
  }

  async verify(request) {
    if (!(request instanceof WebBotAuthRequest) && (!request || typeof request.header !== "function")) {
      throw new TypeError("verify() takes a WebBotAuthRequest.");
    }
    const prepared = this.#prepareRequest(request);
    if (prepared.result) {
      return prepared.result;
    }
    const { signatureInput, signatureHeader, agent } = prepared;
    const parsedSignatures = this.#parseSignatureHeaders(signatureInput, signatureHeader, agent);
    if (parsedSignatures.result) {
      return parsedSignatures.result;
    }
    const inputs = parsedSignatures.inputs;
    const signatures = parsedSignatures.signatures;
    const loaded = await this.#loadKeySet(agent);
    if (loaded.result) {
      return loaded.result;
    }
    const keySet = loaded.keySet;
    return this.#verifyInputs(request, inputs, signatures, keySet, agent);
  }

  #prepareRequest(request) {
    const signatureInput = request.header("Signature-Input");
    const signatureHeader = request.header("Signature");
    if (!signatureInput && !signatureHeader) {
      return { result: WebBotAuthResult.unsigned("The request carries no Signature-Input and no Signature header.") };
    }
    if (!signatureInput || !signatureHeader) {
      return { result: WebBotAuthResult.malformed("Signature-Input and Signature must be sent together.") };
    }
    const parsedAgent = this.#parseSignatureAgent(request);
    if (parsedAgent.result) {
      return parsedAgent;
    }
    const agent = parsedAgent.agent;
    if (this.options.requireHttps && agent.startsWith("http://")) {
      return { result: WebBotAuthResult.malformed("Signature-Agent must be an https origin.", agent) };
    }
    return { signatureInput, signatureHeader, agent };
  }

  #parseSignatureAgent(request) {
    let agent;
    try {
      agent = parseSignatureAgent(request.header("Signature-Agent"));
    } catch (error) {
      logWarning("webbotauth.WebBotAuthVerifier.verify", "The Signature-Agent header could not be read, so the request is answered as malformed.", error);
      return { result: WebBotAuthResult.malformed(error.message) };
    }
    if (agent === null) {
      return { result: WebBotAuthResult.malformed("Signature-Agent is required and names the agent's key directory.") };
    }
    return { agent };
  }

  #parseSignatureHeaders(signatureInput, signatureHeader, agent) {
    try {
      return {
        inputs: parseSignatureInput(signatureInput),
        signatures: parseSignatures(signatureHeader),
      };
    } catch (error) {
      logWarning("webbotauth.WebBotAuthVerifier.verify", `The signature headers of a request naming ${agent} could not be parsed, so it is answered as malformed.`, error);
      return { result: WebBotAuthResult.malformed(error.message, agent) };
    }
  }

  async #loadKeySet(agent) {
    try {
      const keySet = await this.directoryClient.get(agent);
      if (!keySet) {
        return { result: WebBotAuthResult.directoryUnavailable(`The key directory at ${agent} is unavailable or empty.`, agent) };
      }
      return { keySet };
    } catch (error) {
      logWarning("webbotauth.WebBotAuthVerifier.verify", `The key directory at ${agent} could not be read, so the request is answered as directory unavailable.`, error);
      return { result: WebBotAuthResult.directoryUnavailable(`The key directory at ${agent} could not be read: ${error.message}`, agent) };
    }
  }

  async #verifyInputs(request, inputs, signatures, keySet, agent) {
    let failure = null;
    for (const input of inputs) {
      const signature = signatures.get(input.label);
      if (!signature) {
        failure ??= WebBotAuthResult.invalid(`Signature-Input labels '${input.label}' but Signature has no such label.`, null, agent);
        continue;
      }
      const result = await this.verifyOne(request, input, signature, keySet, agent);
      if (result.verified) {
        return result;
      }
      failure ??= result;
    }
    return failure ?? WebBotAuthResult.invalid("No signature could be verified.", null, agent);
  }

  async verifyOne(request, input, signature, keySet, agent) {
    const coverageResult = this.#checkRequiredCoverage(input, agent);
    if (coverageResult) {
      return coverageResult;
    }
    const tagResult = this.#checkTag(input, agent);
    if (tagResult) {
      return tagResult;
    }
    const createdResult = this.#parseCreated(input, agent);
    if (createdResult.result) {
      return createdResult.result;
    }
    const now = this.clock();
    const windowResult = this.#checkCreatedWindow(createdResult.created, now, agent);
    if (windowResult) {
      return windowResult;
    }
    const expiresResult = this.#checkExpires(input, agent, now);
    if (expiresResult) {
      return expiresResult;
    }
    const expiresValue = input.parameter("expires");
    const resolved = this.#resolveKey(input, keySet, agent);
    if (resolved.result) {
      return resolved.result;
    }
    const baseResult = this.#buildSignatureBase(request, input, agent);
    if (baseResult.result) {
      return baseResult.result;
    }
    return this.#runSignatureVerifiers({ request, input, signature, keySet, agent, key: resolved.key, algorithm: resolved.algorithm, signatureBase: baseResult.signatureBase, expiresValue, now });
  }

  #checkRequiredCoverage(input, agent) {
    for (const required of REQUIRED_COMPONENTS) {
      if (!input.covers(required)) {
        return WebBotAuthResult.invalid(`The signature does not cover ${required}, so it could be replayed against another target.`, null, agent);
      }
    }
    return null;
  }

  #checkTag(input, agent) {
    const tag = input.parameter("tag");
    if (typeof tag !== "string" || tag.toLowerCase() !== "web-bot-auth") {
      return WebBotAuthResult.invalid('The signature must carry tag="web-bot-auth"; this request names another signature use.', null, agent);
    }
    return null;
  }

  #parseCreated(input, agent) {
    const createdValue = input.parameter("created");
    if (createdValue === undefined || createdValue === "") {
      return { result: WebBotAuthResult.invalid("The signature has no created parameter.", null, agent) };
    }
    const created = Number(createdValue);
    if (!Number.isInteger(created) || created < 0) {
      return { result: WebBotAuthResult.malformed("The created parameter is not a Unix time.", agent) };
    }
    return { created };
  }

  #checkCreatedWindow(created, now, agent) {
    const createdAt = created * 1000;
    if (createdAt > now + this.options.clockSkewMs) {
      return WebBotAuthResult.invalid("The signature was created in the future.", null, agent);
    }
    if (this.options.maxSignatureAgeMs > 0 && now - createdAt > this.options.maxSignatureAgeMs + this.options.clockSkewMs) {
      return WebBotAuthResult.invalid(`The signature is older than ${this.options.maxSignatureAgeMs / 1000} seconds.`, null, agent);
    }
    return null;
  }

  #checkExpires(input, agent, now) {
    const expiresValue = input.parameter("expires");
    if (expiresValue === undefined || expiresValue === "") {
      return null;
    }
    const expires = Number(expiresValue);
    if (!Number.isInteger(expires) || expires < 0) {
      return WebBotAuthResult.malformed("The expires parameter is not a Unix time.", agent);
    }
    if (now - this.options.clockSkewMs > expires * 1000) {
      return WebBotAuthResult.invalid("The signature has expired.", null, agent);
    }
    return null;
  }

  #resolveKey(input, keySet, agent) {
    const keyId = input.parameter("keyid") ?? null;
    const key = selectKey(keySet, keyId);
    if (!key) {
      return { result: WebBotAuthResult.invalid(keyId === null ? "The key directory publishes no usable key." : `The key directory has no key '${keyId}'.`, keyId, agent) };
    }
    const algorithm = resolveAlgorithm(input.parameter("alg"), key);
    if (algorithm === "") {
      return { result: WebBotAuthResult.unsupported("The signature names no algorithm and the key type cannot be inferred; send an alg parameter.", key.kid, agent) };
    }
    return { key, algorithm };
  }

  #buildSignatureBase(request, input, agent) {
    try {
      return { signatureBase: buildSignatureBase(request, input) };
    } catch (error) {
      logWarning("webbotauth.WebBotAuthVerifier.verify", `The signature base for a request naming ${agent} could not be built, so it is answered as malformed.`, error);
      return { result: WebBotAuthResult.malformed(error.message, agent) };
    }
  }

  async #runSignatureVerifiers(context) {
    const { request, input, signature, keySet, agent, key, algorithm, signatureBase, expiresValue, now } = context;
    let sawInvalid = false;
    let verifierError = null;
    for (const verifier of this.signatureVerifiers) {
      const outcome = await this.#invokeVerifier(verifier, algorithm, key, signatureBase, signature, agent);
      if (outcome.error !== null) {
        verifierError = outcome.error;
      }
      if (outcome.check === WebBotAuthSignatureCheck.Valid) {
        return this.#handleValidSignature(input, agent, key, now, expiresValue);
      }
      if (outcome.check === WebBotAuthSignatureCheck.Invalid) {
        sawInvalid = true;
      }
    }
    if (sawInvalid) {
      const detail = verifierError === null ? "" : ` A signature verifier failed: ${verifierError}`;
      return WebBotAuthResult.invalid(`The signature does not match the request and the published key.${detail}`, key.kid, agent);
    }
    return WebBotAuthResult.unsupported(`Algorithm '${algorithm}' is not supported by the registered verifiers.`, key.kid, agent);
  }

  async #invokeVerifier(verifier, algorithm, key, signatureBase, signature, agent) {
    try {
      const check = await verifier.verify(algorithm, key, signatureBase, signature);
      return { check, error: null };
    } catch (error) {
      logWarning("webbotauth.WebBotAuthVerifier.verify", `A signature verifier failed to run for a request naming ${agent}, so the signature is treated as invalid.`, error);
      return { check: WebBotAuthSignatureCheck.Invalid, error: error.message };
    }
  }

  #handleValidSignature(input, agent, key, now, expiresValue) {
    if (this.options.replayGuardEnabled && this.nonces) {
      const nonceResult = this.#acceptNonce(input, agent, key, now, expiresValue);
      if (nonceResult) {
        return nonceResult;
      }
    }
    return WebBotAuthResult.ok(key.kid ?? "unknown", agent);
  }

  #acceptNonce(input, agent, key, now, expiresValue) {
    const nonce = input.parameter("nonce");
    if (!nonce) {
      return null;
    }
    // Retention is capped by what this verifier accepts, never by the signer's own `expires`: a far-future
    // expiry would otherwise pin the nonce in memory and let one agent fill the guard.
    const cap = now + (this.options.maxSignatureAgeMs > 0 ? this.options.maxSignatureAgeMs : 0) + this.options.clockSkewMs;
    const until = expiresValue && expiresValue !== "" ? Math.min(Number(expiresValue) * 1000, cap) : cap;
    const nonceKey = JSON.stringify([agent, key.kid, nonce]);
    if (!this.nonces.tryAccept(nonceKey, until)) {
      return WebBotAuthResult.invalid("The nonce was already used; this is a replayed request.", key.kid, agent);
    }
    return null;
  }
}

function selectKey(keySet, keyId) {
  if (keyId !== null && keyId !== undefined && keyId !== "") {
    return keySet.keys.find((key) => key.kid === keyId) ?? null;
  }
  return keySet.keys.length > 0 ? keySet.keys[0] : null;
}

function resolveAlgorithm(declared, key) {
  if (normalizeAlgorithm(declared)) {
    return declared.trim();
  }
  if (normalizeAlgorithm(key.alg)) {
    return key.alg.trim();
  }
  if (key.kty === "EC") {
    if (key.crv === "P-256") {
      return "ecdsa-p256-sha256";
    }
    if (key.crv === "P-384") {
      return "ecdsa-p384-sha384";
    }
  }
  if (key.kty === "RSA") {
    return "rsa-v1_5-sha256";
  }
  if (key.kty === "OKP" && key.crv === "Ed25519") {
    return "ed25519";
  }
  return "";
}

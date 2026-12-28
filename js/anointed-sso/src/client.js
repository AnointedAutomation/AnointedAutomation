// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// "Sign in with Anointed Automation": a server-side OpenID Connect client (authorization code + PKCE S256,
// state and nonce) for the Anointed Automation identity provider. SERVER ONLY: it holds the client secret
// and performs the token exchange. Never ship it to a browser or mobile bundle.
//
// The flow secrets (state, nonce, PKCE code_verifier and an optional validated return target) ride ONE
// short-lived httpOnly cookie between the start and callback requests, so no server session store is needed.

import { AnointedSsoError } from "./errors.js";
import { base64UrlToJson, jsonToBase64Url } from "./encoding.js";
import { randomBase64Url, sha256Base64Url, timingSafeEqual } from "./crypto.js";
import { assertAudience, validateIdTokenClaims, verifyJwsRs256 } from "./jwt.js";
import { serializeCookie } from "./cookies.js";
import { logError, logWarning, wasReported, withoutMessage } from "./log.js";
import { createReturnToValidator, isLoopbackHost, safeRelativePath } from "./returnTo.js";

/** The production issuer. Pass it explicitly as `issuer`; it is exported so apps do not retype it. */
export const ANOINTED_ISSUER = "https://api.anointedautomation.net/";

/**
 * Default scope. `profile` is deliberately left out: requesting it makes the consent screen stop users who
 * have no unique handle yet and ask them to pick a username first. Add it only when the app needs a name.
 */
export const DEFAULT_SCOPE = "openid email";

/** The member a back-channel Logout Token's `events` claim must carry. */
export const BACKCHANNEL_LOGOUT_EVENT = "http://schemas.openid.net/event/backchannel-logout";

const DEFAULTS = Object.freeze({
  scope: DEFAULT_SCOPE,
  cookieName: "aa_sso_flow",
  cookiePath: "/",
  flowTtlSeconds: 600,
  clockSkewSeconds: 60,
  metadataTtlSeconds: 3600,
});

const RESERVED_AUTHORIZE_PARAMS = new Set([
  "client_id",
  "redirect_uri",
  "response_type",
  "scope",
  "state",
  "nonce",
  "code_challenge",
  "code_challenge_method",
]);

/**
 * @summary    Whether a value is a non-null, non-array object.
 * @param {unknown} value
 * @returns {boolean}
 */
function isPlainObject(value) {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

/** Longest error-body excerpt kept on an AnointedSsoError (`bodySnippet`). */
const BODY_SNIPPET_LENGTH = 300;

/** Minimum seconds between forced JWKS refetches (unknown `kid`), so bad tokens cannot flood the issuer. */
export const JWKS_REFETCH_COOLDOWN_SECONDS = 60;

/**
 * @summary    The start of an error response body, on one line, for logs (an HTML 502 page is recognizable from it).
 * @param {string} text
 * @returns {string}
 */
function bodySnippet(text) {
  const flat = text.replace(/\s+/g, " ").trim();
  if (flat === "") return "(empty body)";
  return flat.length <= BODY_SNIPPET_LENGTH ? flat : `${flat.slice(0, BODY_SNIPPET_LENGTH)}...`;
}

/**
 * @summary    A non-empty string claim, or null.
 * @param {unknown} value
 * @returns {string | null}
 */
function stringOrNull(value) {
  return typeof value === "string" && value !== "" ? value : null;
}

/**
 * @summary    Whether a URL points at the local machine (http is allowed only there, for development).
 * @param {URL} url
 * @returns {boolean}
 */
function isLoopback(url) {
  return isLoopbackHost(url.hostname);
}

/**
 * @summary    Parse an absolute https URL (http only for loopback hosts) or throw a coded error.
 * @description
 *   The loopback allowance exists for local test providers. Anointed Automation itself registers https
 *   callbacks only, so an http://localhost redirect URI never works against the real issuer.
 * @param {unknown} value
 * @param {string} label  What the URL is, for the error message.
 * @param {string} code   Error code to raise.
 * @returns {URL}
 */
function parseSecureUrl(value, label, code) {
  let url;
  try {
    url = new URL(String(value));
  } catch (err) {
    logError("client.parseSecureUrl", `${label} is not an absolute URL, so the configuration is rejected.`, err);
    throw new AnointedSsoError(code, `${label} is not an absolute URL`, { cause: err });
  }
  if (url.protocol !== "https:" && !(url.protocol === "http:" && isLoopback(url))) {
    throw new AnointedSsoError(code, `${label} must use https (http is allowed only for localhost)`);
  }
  if (url.hash !== "") throw new AnointedSsoError(code, `${label} must not contain a fragment`);
  return url;
}

/**
 * @summary    Read a required non-empty string from the config.
 * @param {Record<string, unknown>} config
 * @param {string} key
 * @returns {string}
 */
function requireConfigString(config, key) {
  const value = config[key];
  if (typeof value !== "string" || value.trim() === "") {
    throw new AnointedSsoError("config", `${key} is required`);
  }
  return value;
}

/**
 * @summary    Read an optional config value, using the documented default when it is not supplied.
 * @param {Record<string, unknown>} config
 * @param {keyof typeof DEFAULTS} key
 * @returns {any}
 */
function optionOrDefault(config, key) {
  return config[key] === undefined ? DEFAULTS[key] : config[key];
}

/**
 * @summary    Read a positive finite number option.
 * @param {Record<string, unknown>} config
 * @param {keyof typeof DEFAULTS} key
 * @returns {number}
 */
function positiveNumberOption(config, key) {
  const value = optionOrDefault(config, key);
  if (typeof value !== "number" || !Number.isFinite(value) || value <= 0) {
    throw new AnointedSsoError("config", `${key} must be a positive number`);
  }
  return value;
}

/**
 * @summary    Keep a return target only when it is safe (blocks open redirects).
 * @description
 *   With no options: accepts a same-site path like "/account?tab=1"; rejects absolute URLs,
 *   protocol-relative "//evil.example", backslash tricks, control characters and anything over 2048
 *   characters. With `allowedReturnOrigins` and/or `isAllowedReturnTo`, an absolute http(s) URL is also kept
 *   (normalized) when its origin is listed or the predicate approves it; https only, http only for a loopback
 *   host, never credentials, never another scheme.
 * @param {unknown} value
 * @param {{allowedReturnOrigins?: string[], isAllowedReturnTo?: (url: URL) => boolean}} [options]
 * @returns {string | null}
 */
export function safeReturnTo(value, options) {
  if (options === undefined) return safeRelativePath(value);
  return createReturnToValidator(options)(value);
}

/**
 * @summary    Validate a resolved redirect URI: secure URL, and on the allowlist when one is configured.
 * @param {unknown} value
 * @param {Set<string> | null} allowed
 * @param {string} code  Error code to raise.
 * @returns {{uri: string, url: URL}}
 */
function checkRedirectUri(value, allowed, code) {
  if (typeof value !== "string" || value.trim() === "") throw new AnointedSsoError(code, "redirectUri must be a non-empty string");
  const url = parseSecureUrl(value, "redirectUri", code);
  if (allowed !== null && !allowed.has(value)) {
    throw new AnointedSsoError(code, `redirectUri ${value} is not in allowedRedirectUris`);
  }
  return { uri: value, url };
}

/**
 * @summary    Read and validate the client secret, which is optional until a token request.
 * @param {Record<string, unknown>} config
 * @returns {string | null}
 */
function readClientSecret(config) {
  if (config.clientSecret === undefined) return null;
  if (typeof config.clientSecret !== "string" || config.clientSecret.trim() === "") {
    throw new AnointedSsoError("config", "clientSecret must be a non-empty string when given");
  }
  return config.clientSecret;
}

/**
 * @summary    Read the issuer and client id, which are always required.
 * @param {Record<string, unknown>} config
 * @returns {{issuer: string, clientId: string, clientSecret: string | null}}
 */
function readIdentity(config) {
  const issuer = requireConfigString(config, "issuer");
  parseSecureUrl(issuer, "issuer", "config");
  const clientId = requireConfigString(config, "clientId");
  return { issuer, clientId, clientSecret: readClientSecret(config) };
}

/**
 * @summary    Read and validate the allowed redirect URIs, or null when the allowlist is not configured.
 * @param {Record<string, unknown>} config
 * @returns {Set<string> | null}
 */
function readAllowedRedirectUris(config) {
  if (config.allowedRedirectUris === undefined) return null;
  if (!Array.isArray(config.allowedRedirectUris) || config.allowedRedirectUris.length === 0) {
    throw new AnointedSsoError("config", "allowedRedirectUris must be a non-empty array");
  }
  for (const entry of config.allowedRedirectUris) checkRedirectUri(entry, null, "config");
  return new Set(config.allowedRedirectUris);
}

/**
 * @summary    Read the configured redirect URI: a per-request resolver or one checked static value.
 * @param {Record<string, unknown>} config
 * @param {Set<string> | null} allowedRedirectUris
 * @returns {{resolver: ((request: unknown) => string) | null, uri: string | null, url: URL | null}}
 */
function readConfiguredRedirect(config, allowedRedirectUris) {
  if (typeof config.redirectUri === "function") {
    return { resolver: config.redirectUri, uri: null, url: null };
  }
  const checked = checkRedirectUri(requireConfigString(config, "redirectUri"), allowedRedirectUris, "config");
  return { resolver: null, uri: checked.uri, url: checked.url };
}

/**
 * @summary    Read the space-separated scope and require the openid scope.
 * @param {Record<string, unknown>} config
 * @returns {string[]}
 */
function readScope(config) {
  const scope = optionOrDefault(config, "scope");
  if (typeof scope !== "string") throw new AnointedSsoError("config", "scope must be a string");
  const scopes = scope.split(" ").filter((part) => part !== "");
  if (!scopes.includes("openid")) throw new AnointedSsoError("config", "scope must include openid");
  return scopes;
}

/**
 * @summary    Read the flow cookie name, path and TTL options.
 * @param {Record<string, unknown>} config
 * @returns {{cookieName: string, cookiePath: string, flowTtlSeconds: number, clockSkewSeconds: number, metadataTtlSeconds: number}}
 */
function readCookieSettings(config) {
  const cookieName = optionOrDefault(config, "cookieName");
  const cookiePath = optionOrDefault(config, "cookiePath");
  if (typeof cookieName !== "string" || cookieName === "") throw new AnointedSsoError("config", "cookieName must be a string");
  if (typeof cookiePath !== "string" || !cookiePath.startsWith("/")) throw new AnointedSsoError("config", "cookiePath must start with /");
  return {
    cookieName,
    cookiePath,
    flowTtlSeconds: positiveNumberOption(config, "flowTtlSeconds"),
    clockSkewSeconds: positiveNumberOption(config, "clockSkewSeconds"),
    metadataTtlSeconds: positiveNumberOption(config, "metadataTtlSeconds"),
  };
}

/**
 * @summary    Read the fetch implementation, clock and email-verification policy.
 * @param {Record<string, unknown>} config
 * @returns {{fetchImpl: typeof fetch, clock: () => number, requireVerifiedEmail: boolean | undefined}}
 */
function readRuntimeSettings(config) {
  const fetchImpl = config.fetch === undefined ? globalThis.fetch : config.fetch;
  if (typeof fetchImpl !== "function") throw new AnointedSsoError("config", "no fetch implementation is available");
  const clock = config.now === undefined ? () => Math.floor(Date.now() / 1000) : config.now;
  if (typeof clock !== "function") throw new AnointedSsoError("config", "now must be a function");
  if (config.requireVerifiedEmail !== undefined && typeof config.requireVerifiedEmail !== "boolean") {
    throw new AnointedSsoError("config", "requireVerifiedEmail must be a boolean");
  }
  return { fetchImpl, clock, requireVerifiedEmail: config.requireVerifiedEmail };
}

/**
 * @summary    Resolve the email-verification policy, defaulting to the email scope when not supplied.
 * @param {Record<string, unknown>} config
 * @param {string[]} scopes
 * @returns {boolean}
 */
function resolveRequireVerifiedEmail(config, scopes) {
  return config.requireVerifiedEmail === undefined ? scopes.includes("email") : config.requireVerifiedEmail;
}

/**
 * @summary    Read the flow cookie domain, or undefined when the cookie is host-only.
 * @param {Record<string, unknown>} config
 * @returns {string | undefined}
 */
function readCookieDomain(config) {
  if (config.cookieDomain === undefined) return undefined;
  if (typeof config.cookieDomain !== "string" || config.cookieDomain === "") {
    throw new AnointedSsoError("config", "cookieDomain must be a non-empty string");
  }
  return config.cookieDomain;
}

/**
 * @summary    Build the flow cookie options, adding the configured domain when present.
 * @param {{cookiePath: string, flowTtlSeconds: number, redirectUrl: URL | null, cookieDomain: string | undefined}} settings
 * @returns {Record<string, unknown>}
 */
function buildCookieOptions({ cookiePath, flowTtlSeconds, redirectUrl, cookieDomain }) {
  const cookieOptions = {
    path: cookiePath,
    maxAge: flowTtlSeconds,
    httpOnly: true,
    // With a per-request redirect URI the flow cookie's Secure flag follows the resolved URI; this default
    // (used by clearFlowCookie) is Secure unless the static redirect URI is a plain-http localhost one.
    secure: redirectUrl === null ? true : redirectUrl.protocol === "https:",
    sameSite: "Lax",
  };
  if (cookieDomain !== undefined) cookieOptions.domain = cookieDomain;
  return cookieOptions;
}

/**
 * @summary    Serialize an empty value with the cookie name to fail at config time on an invalid name.
 * @param {string} cookieName
 * @param {Record<string, unknown>} cookieOptions
 * @throws {AnointedSsoError} `config` when the cookie name is not valid.
 */
function assertValidCookieName(cookieName, cookieOptions) {
  try {
    serializeCookie(cookieName, "", cookieOptions);
  } catch (err) {
    logError("client.createAnointedClient", `cookieName ${cookieName} is not a valid cookie name, so the client is not created.`, err);
    throw new AnointedSsoError("config", `cookieName ${cookieName} is not a valid cookie name`, { cause: err });
  }
}

/**
 * @summary    Validate the client configuration up front and return the settings the client closes over.
 * @param {Record<string, unknown>} config
 * @returns {Record<string, unknown>}
 */
function parseConfig(config) {
  if (!isPlainObject(config)) throw new AnointedSsoError("config", "config object is required");
  const identity = readIdentity(config);
  const allowedRedirectUris = readAllowedRedirectUris(config);
  const redirect = readConfiguredRedirect(config, allowedRedirectUris);
  const validateReturnTo = createReturnToValidator({
    allowedReturnOrigins: config.allowedReturnOrigins,
    isAllowedReturnTo: config.isAllowedReturnTo,
  });
  const scopes = readScope(config);
  const cookies = readCookieSettings(config);
  const runtime = readRuntimeSettings(config);
  return {
    ...identity,
    allowedRedirectUris,
    redirectUri: redirect.uri,
    redirectUrl: redirect.url,
    redirectUriResolver: redirect.resolver,
    validateReturnTo,
    scopes,
    ...cookies,
    fetchImpl: runtime.fetchImpl,
    clock: runtime.clock,
    requireVerifiedEmail: resolveRequireVerifiedEmail(config, scopes),
    cookieDomain: readCookieDomain(config),
  };
}

/**
 * @summary    Whether a decoded flow cookie has the required non-empty string claims and a numeric timestamp.
 * @param {unknown} body
 * @returns {boolean}
 */
function isFlowCookieBody(body) {
  return isPlainObject(body)
    && typeof body.s === "string" && body.s !== ""
    && typeof body.n === "string" && body.n !== ""
    && typeof body.v === "string" && body.v !== ""
    && typeof body.t === "number";
}

/**
 * @summary    Create a "Sign in with Anointed Automation" client.
 * @description
 *   Validates the configuration immediately (fail fast). Discovery and JWKS are fetched lazily and cached
 *   for `metadataTtlSeconds`; the JWKS is refetched once when a token names an unknown `kid` (key rotation).
 *
 * @param {object} config
 * @param {string} config.issuer        `https://api.anointedautomation.net/` (export ANOINTED_ISSUER).
 * @param {string} config.clientId      `aa_<your key id>`.
 * @param {string} [config.clientSecret]  From the admin "Sign-in" dialog. Server only. Not needed to START a
 *   sign-in; required (checked when used) by the code exchange, refresh and revoke.
 * @param {string | ((request: unknown) => string)} config.redirectUri  The exact registered callback URL, or a
 *   function of the request (the web adapter passes the Request, the Express adapter the node request) so one
 *   client can serve several hosts. Every resolved value must be https. (The kit also accepts http on localhost
 *   for a local test provider; Anointed Automation registers https callbacks only.)
 * @param {string[]} [config.allowedRedirectUris]  When set, every redirect URI must be exactly one of these.
 * @param {string[]} [config.allowedReturnOrigins] Origins an absolute `returnTo` may point at, e.g.
 *   "https://www.example.com", "https://*.example.com", "http://localhost:3000". Default: same-site paths only.
 * @param {(url: URL) => boolean} [config.isAllowedReturnTo]  Custom approval for an absolute `returnTo`
 *   (still https only, http only for localhost, never credentials or another scheme).
 * @param {string} [config.scope]       Space separated; must include `openid`. Default `openid email`.
 * @param {boolean} [config.requireVerifiedEmail]  Default: true when the scope includes `email`.
 * @param {string} [config.cookieName]  Flow cookie name. Default `aa_sso_flow`.
 * @param {string} [config.cookiePath]  Flow cookie path. Default `/`.
 * @param {string} [config.cookieDomain] Flow cookie domain. Default: host-only.
 * @param {number} [config.flowTtlSeconds]     Flow cookie lifetime. Default 600.
 * @param {number} [config.clockSkewSeconds]   Allowed clock skew. Default 60.
 * @param {number} [config.metadataTtlSeconds] Discovery/JWKS cache lifetime. Default 3600.
 * @param {typeof fetch} [config.fetch]  Fetch implementation. Default `globalThis.fetch`.
 * @param {() => number} [config.now]    Clock in seconds since the epoch (tests).
 * @returns {AnointedClient}
 * @throws {AnointedSsoError} `config` when anything is missing or invalid.
 */
export function createAnointedClient(config) {
  const {
    issuer,
    clientId,
    clientSecret,
    allowedRedirectUris,
    redirectUri,
    redirectUrl,
    redirectUriResolver,
    validateReturnTo,
    scopes,
    cookieName,
    cookiePath,
    flowTtlSeconds,
    clockSkewSeconds,
    metadataTtlSeconds,
    fetchImpl,
    clock,
    requireVerifiedEmail,
    cookieDomain,
  } = parseConfig(config);

  const cookieOptions = buildCookieOptions({ cookiePath, flowTtlSeconds, redirectUrl, cookieDomain });
  assertValidCookieName(cookieName, cookieOptions);

  let discoveryCache = null;
  let discoveryPending = null;
  let jwksCache = null;
  let jwksPending = null;
  let jwksForcedAt = null;

  /**
   * @summary    Fetch and parse a JSON response, raising a coded error on transport or HTTP failure.
   * @param {string} url
   * @param {RequestInit} init
   * @param {string} failCode
   * @returns {Promise<any>} Parsed body, or null for an empty body.
   */
  async function requestJson(url, init, failCode) {
    let response;
    try {
      response = await fetchImpl(url, init);
    } catch (err) {
      logError("client.requestJson", `The request to ${url} failed, so the call stops with ${failCode}.`, err);
      throw new AnointedSsoError(failCode, `${url} request failed: ${err instanceof Error ? err.message : String(err)}`, {
        cause: err,
      });
    }
    const text = await response.text();
    let body = null;
    if (text !== "") {
      try {
        body = JSON.parse(text);
      } catch (err) {
        logWarning("client.requestJson", `The body of ${url} is not JSON, so it is read as empty; only the error type is logged because the parse message quotes the body.`, withoutMessage(err));
        body = null;
      }
    }
    if (!response.ok) {
      const oauthError = isPlainObject(body) && typeof body.error === "string" ? body.error : undefined;
      const detail = oauthError === undefined ? "" : ` ${oauthError}`;
      throw new AnointedSsoError(failCode, `${url} -> ${response.status}${detail}`, {
        status: response.status,
        oauthError,
        bodySnippet: bodySnippet(text),
      });
    }
    return body;
  }

  /**
   * @summary    POST an application/x-www-form-urlencoded body authenticated with the client secret.
   * @param {string} url
   * @param {Record<string, string>} fields
   * @param {string} failCode
   * @returns {Promise<any>}
   */
  function postForm(url, fields, failCode) {
    if (clientSecret === null) {
      throw new AnointedSsoError("config", "clientSecret is required to call the token endpoint (confidential client)");
    }
    const body = new URLSearchParams({ ...fields, client_id: clientId, client_secret: clientSecret });
    return requestJson(
      url,
      {
        method: "POST",
        headers: { "content-type": "application/x-www-form-urlencoded", accept: "application/json" },
        body: body.toString(),
      },
      failCode,
    );
  }

  /**
   * @summary    The issuer's discovery document (cached).
   * @param {{force?: boolean}} [opts]
   * @returns {Promise<Record<string, any>>}
   */
  async function discover(opts = {}) {
    if (opts.force !== true && discoveryCache !== null && discoveryCache.expiresAt > clock()) return discoveryCache.value;
    if (discoveryPending !== null) return discoveryPending;
    discoveryPending = (async () => {
      const url = `${issuer.replace(/\/+$/, "")}/.well-known/openid-configuration`;
      const doc = await requestJson(url, { headers: { accept: "application/json" } }, "discovery");
      if (!isPlainObject(doc)) throw new AnointedSsoError("discovery", "discovery document is not a JSON object");
      if (doc.issuer !== issuer) {
        throw new AnointedSsoError("discovery", `discovery issuer ${String(doc.issuer)} does not match ${issuer}`);
      }
      for (const key of ["authorization_endpoint", "token_endpoint", "jwks_uri"]) {
        if (typeof doc[key] !== "string") throw new AnointedSsoError("discovery", `discovery document has no ${key}`);
        parseSecureUrl(doc[key], key, "discovery");
      }
      if (Array.isArray(doc.code_challenge_methods_supported) && !doc.code_challenge_methods_supported.includes("S256")) {
        throw new AnointedSsoError("discovery", "provider does not advertise PKCE S256");
      }
      discoveryCache = { value: doc, expiresAt: clock() + metadataTtlSeconds };
      return doc;
    })();
    try {
      return await discoveryPending;
    } finally {
      discoveryPending = null;
    }
  }

  /**
   * @summary    The issuer's JWKS (cached). A forced refetch (unknown kid) runs at most once per
   *   JWKS_REFETCH_COOLDOWN_SECONDS; inside the cooldown the cached JWKS is returned.
   * @param {{force?: boolean}} [opts]
   * @returns {Promise<{keys: Array<Record<string, any>>}>}
   */
  async function getJwks(opts = {}) {
    if (opts.force !== true && jwksCache !== null && jwksCache.expiresAt > clock()) return jwksCache.value;
    if (jwksPending !== null) return jwksPending;
    if (opts.force === true) {
      // A token naming an unknown kid forces a refetch; the cooldown keeps a flood of such tokens from turning
      // into a flood of JWKS requests against the issuer.
      if (jwksCache !== null && jwksForcedAt !== null && clock() - jwksForcedAt < JWKS_REFETCH_COOLDOWN_SECONDS) {
        return jwksCache.value;
      }
      jwksForcedAt = clock();
    }
    jwksPending = (async () => {
      const doc = await discover();
      const jwks = await requestJson(doc.jwks_uri, { headers: { accept: "application/json" } }, "http");
      if (!isPlainObject(jwks) || !Array.isArray(jwks.keys)) throw new AnointedSsoError("http", "JWKS has no keys array");
      jwksCache = { value: jwks, expiresAt: clock() + metadataTtlSeconds };
      return jwks;
    })();
    try {
      return await jwksPending;
    } finally {
      jwksPending = null;
    }
  }

  /**
   * @summary    Verify a JWS against the JWKS, refetching once on an unknown `kid` (key rotation).
   * @param {string} token
   * @returns {Promise<{header: Record<string, any>, payload: Record<string, any>}>}
   */
  async function verifyWithJwks(token) {
    try {
      return await verifyJwsRs256(token, await getJwks());
    } catch (err) {
      if (err instanceof Error && err.unknownKid === true) {
        logWarning("client.verifyWithJwks", "The token names a key id the cached JWKS does not hold, so the JWKS is fetched again.", err);
        return verifyJwsRs256(token, await getJwks({ force: true }));
      }
      // Not logged here: validateIdToken and verifyLogoutToken decide the outcome of a rejected token and log it once.
      throw err;
    }
  }

  /**
   * @summary    Verify an ID token's signature and claims.
   * @param {string} idToken
   * @param {string | null} nonce  Expected nonce, or null to skip (refresh).
   * @returns {Promise<Record<string, any>>} The claims.
   */
  async function validateIdToken(idToken, nonce) {
    try {
      const { payload } = await verifyWithJwks(idToken);
      validateIdTokenClaims(payload, { issuer, clientId, nonce, now: clock(), clockSkewSeconds });
      return payload;
    } catch (err) {
      // A rejected token is attacker-supplied input: Warning, and once, unless the step that failed already logged it.
      if (!wasReported(err)) logWarning("client.validateIdToken", "The id_token was rejected, so the call stops.", err);
      if (err instanceof AnointedSsoError) throw err;
      throw new AnointedSsoError("id_token_invalid", `id_token rejected: ${err instanceof Error ? err.message : String(err)}`, {
        cause: err,
      });
    }
  }

  /**
   * @summary    The app-facing user from validated ID token claims.
   * @param {Record<string, any>} claims
   * @returns {AnointedUser}
   */
  function userFromClaims(claims) {
    const emailVerified = claims.email_verified === true;
    // Normalized (trimmed, lowercase) for matching; the raw claim stays on `claims.email`.
    const email =
      emailVerified && typeof claims.email === "string" && claims.email.trim() !== "" ? claims.email.trim().toLowerCase() : null;
    if (requireVerifiedEmail && email === null) {
      throw new AnointedSsoError("email_not_verified", "the ID token carries no verified email");
    }
    return {
      sub: claims.sub,
      email,
      emailVerified: email !== null,
      name: stringOrNull(claims.name),
      preferredUsername: stringOrNull(claims.preferred_username),
      givenName: stringOrNull(claims.given_name),
      familyName: stringOrNull(claims.family_name),
      picture: stringOrNull(claims.picture),
      sid: stringOrNull(claims.sid),
    };
  }

  /**
   * @summary    Normalize a token endpoint response.
   * @param {Record<string, any>} raw
   * @returns {AnointedTokens}
   */
  function normalizeTokens(raw) {
    return {
      accessToken: stringOrNull(raw.access_token),
      idToken: stringOrNull(raw.id_token),
      refreshToken: stringOrNull(raw.refresh_token),
      tokenType: stringOrNull(raw.token_type),
      scope: stringOrNull(raw.scope),
      expiresAt: typeof raw.expires_in === "number" ? clock() + raw.expires_in : null,
    };
  }

  /**
   * @summary    Decode the flow cookie value; null when absent or malformed.
   * @param {unknown} value
   * @returns {{state: string, nonce: string, verifier: string, createdAt: number, returnTo: string | null} | null}
   */
  function decodeFlowCookie(value) {
    if (typeof value !== "string" || value === "") return null;
    let body;
    try {
      body = base64UrlToJson(value);
    } catch (err) {
      logWarning("client.decodeFlowCookie", "The flow cookie is not base64url JSON, so it is treated as missing; only the error type is logged because the message can quote the cookie.", withoutMessage(err));
      return null;
    }
    if (!isFlowCookieBody(body)) return null;
    return { state: body.s, nonce: body.n, verifier: body.v, createdAt: body.t, returnTo: validateReturnTo(body.r) };
  }

  /**
   * @summary    The redirect URI for one sign-in: a per-call value, else the configured function of the
   *             request, else the static URI. Always a secure URL and, when configured, on the allowlist.
   * @param {{redirectUri?: unknown, request?: unknown}} opts
   * @returns {{uri: string, url: URL}}
   * @throws {AnointedSsoError} `redirect_uri_rejected` when a per-request value fails validation.
   */
  function resolveRedirect(opts) {
    if (opts.redirectUri !== undefined) return checkRedirectUri(opts.redirectUri, allowedRedirectUris, "redirect_uri_rejected");
    if (redirectUriResolver !== null) {
      let value;
      try {
        value = redirectUriResolver(opts.request);
      } catch (err) {
        logError("client.resolveRedirect", "The redirectUri function threw, so the sign-in stops.", err);
        throw new AnointedSsoError("redirect_uri_rejected", "the redirectUri function threw", { cause: err });
      }
      return checkRedirectUri(value, allowedRedirectUris, "redirect_uri_rejected");
    }
    return { uri: redirectUri, url: redirectUrl };
  }

  /**
   * @summary    The redirect URI the client would use for a request (validated).
   * @param {unknown} [request]  Passed to a `redirectUri` function; ignored for a static URI.
   * @returns {string}
   */
  function resolveRedirectUri(request) {
    return resolveRedirect({ request }).uri;
  }

  /**
   * @summary    Start a sign-in: the authorize URL plus the flow cookie to set on the redirect response.
   * @param {object} [opts]
   * @param {string} [opts.returnTo]    Same-site path (or allowlisted absolute URL) to land on after sign-in; dropped if unsafe.
   * @param {string} [opts.prompt]      e.g. "login" to force re-authentication.
   * @param {string} [opts.loginHint]   Pre-fills the sign-in page.
   * @param {Record<string, string>} [opts.extraParams] Additional authorize parameters (not the reserved ones).
   * @param {string} [opts.redirectUri] This call's redirect URI (validated; overrides the configured one).
   * @param {unknown} [opts.request]    Passed to a `redirectUri` function.
   * @returns {Promise<{url: string, state: string, redirectUri: string, cookie: {name: string, value: string, options: object}, setCookieHeader: string}>}
   */
  async function createAuthorizeRequest(opts = {}) {
    if (!isPlainObject(opts)) throw new AnointedSsoError("config", "options must be an object");
    const redirect = resolveRedirect(opts);
    const doc = await discover();
    const state = await randomBase64Url(32);
    const nonce = await randomBase64Url(32);
    const verifier = await randomBase64Url(48);
    const challenge = await sha256Base64Url(verifier);

    const url = new URL(doc.authorization_endpoint);
    url.searchParams.set("client_id", clientId);
    url.searchParams.set("redirect_uri", redirect.uri);
    url.searchParams.set("response_type", "code");
    url.searchParams.set("scope", scopes.join(" "));
    url.searchParams.set("state", state);
    url.searchParams.set("nonce", nonce);
    url.searchParams.set("code_challenge", challenge);
    url.searchParams.set("code_challenge_method", "S256");
    if (opts.prompt !== undefined) url.searchParams.set("prompt", String(opts.prompt));
    if (opts.loginHint !== undefined) url.searchParams.set("login_hint", String(opts.loginHint));
    if (opts.extraParams !== undefined) {
      if (!isPlainObject(opts.extraParams)) throw new AnointedSsoError("config", "extraParams must be an object");
      for (const [key, value] of Object.entries(opts.extraParams)) {
        if (RESERVED_AUTHORIZE_PARAMS.has(key)) throw new AnointedSsoError("config", `extraParams may not set ${key}`);
        url.searchParams.set(key, String(value));
      }
    }

    const flow = { s: state, n: nonce, v: verifier, t: clock() };
    const returnTo = validateReturnTo(opts.returnTo);
    if (returnTo !== null) flow.r = returnTo;
    const value = jsonToBase64Url(flow);
    const options = { ...cookieOptions, secure: redirect.url.protocol === "https:" };
    return {
      url: url.toString(),
      state,
      redirectUri: redirect.uri,
      cookie: { name: cookieName, value, options: { ...options } },
      setCookieHeader: serializeCookie(cookieName, value, options),
    };
  }

  /**
   * @summary    Finish a sign-in on the callback request.
   * @description
   *   In order: the flow cookie must exist; `state` must match it (constant time) before anything else,
   *   on success and error alike; the flow must not be older than `flowTtlSeconds`; `iss`, when sent, must
   *   be our issuer (RFC 9207); a provider `error` is raised as `access_denied` / `provider_error`; the
   *   code is exchanged with the client secret and PKCE verifier; the ID token is verified (RS256 via
   *   JWKS, iss, aud/azp, exp/iat with skew, nonce, sub) and, when required, a verified email is enforced.
   *   Always clear the flow cookie afterwards (`clearFlowCookieHeader()`), on success or failure.
   * @param {object} input
   * @param {string} [input.url]  The full (or path-relative) callback request URL.
   * @param {URLSearchParams | Record<string, string>} [input.query]  The callback query, instead of `url`.
   * @param {string | undefined} input.cookieValue  The flow cookie value from the request.
   * @param {string} [input.redirectUri]  This call's redirect URI (must equal the one used at start).
   * @param {unknown} [input.request]     Passed to a `redirectUri` function.
   * @returns {Promise<{user: AnointedUser, claims: Record<string, any>, tokens: AnointedTokens, returnTo: string | null}>}
   */
  async function handleCallback(input) {
    if (!isPlainObject(input)) throw new AnointedSsoError("config", "handleCallback needs { url | query, cookieValue }");
    const redirect = resolveRedirect(input);
    const params = readCallbackParams(input, redirect);
    const flow = requireFlow(input.cookieValue);
    requireMatchingState(params, flow);
    requireFreshFlow(flow);
    requireMatchingIssuer(params);
    requireNoProviderError(params);
    const code = requireCode(params);

    const doc = await discover();
    const raw = await postForm(
      doc.token_endpoint,
      { grant_type: "authorization_code", code, redirect_uri: redirect.uri, code_verifier: flow.verifier },
      "token_exchange",
    );
    if (!isPlainObject(raw) || typeof raw.id_token !== "string") {
      throw new AnointedSsoError("token_exchange", "the token response has no id_token");
    }
    const claims = await validateIdToken(raw.id_token, flow.nonce);
    return { user: userFromClaims(claims), claims, tokens: normalizeTokens(raw), returnTo: flow.returnTo };
  }

  /**
   * @summary    Read the callback query from a URL, URLSearchParams or a plain object.
   * @description
   *   A URL is resolved against the redirect URI so a path-relative callback works.
   * @param {{url?: string, query?: unknown}} input
   * @param {{uri: string}} redirect
   * @returns {URLSearchParams}
   * @throws {AnointedSsoError} `config` when neither url nor query is usable.
   */
  function readCallbackParams(input, redirect) {
    if (typeof input.url === "string") return new URL(input.url, redirect.uri).searchParams;
    if (input.query instanceof URLSearchParams) return input.query;
    if (isPlainObject(input.query)) {
      return new URLSearchParams(Object.entries(input.query).filter(([, value]) => typeof value === "string"));
    }
    throw new AnointedSsoError("config", "handleCallback needs url or query");
  }

  /**
   * @summary    Decode the flow cookie, throwing when it is absent or malformed.
   * @param {unknown} cookieValue
   * @returns {{state: string, nonce: string, verifier: string, createdAt: number, returnTo: string | null}}
   */
  function requireFlow(cookieValue) {
    const flow = decodeFlowCookie(cookieValue);
    if (flow === null) throw new AnointedSsoError("flow_missing", "the sign-in flow cookie is missing or malformed");
    return flow;
  }

  /**
   * @summary    Reject the callback when the state does not match the flow cookie.
   * @param {URLSearchParams} params
   * @param {{state: string}} flow
   */
  function requireMatchingState(params, flow) {
    if (!timingSafeEqual(params.get("state"), flow.state)) throw new AnointedSsoError("state_mismatch", "state does not match the flow cookie");
  }

  /**
   * @summary    Reject the callback when the flow cookie is too old.
   * @param {{createdAt: number}} flow
   */
  function requireFreshFlow(flow) {
    if (clock() - flow.createdAt > flowTtlSeconds) throw new AnointedSsoError("flow_expired", "the sign-in flow expired");
  }

  /**
   * @summary    Reject the callback when its `iss` does not match the configured issuer.
   * @param {URLSearchParams} params
   */
  function requireMatchingIssuer(params) {
    const iss = params.get("iss");
    if (iss !== null && iss !== issuer) throw new AnointedSsoError("issuer_mismatch", `callback iss ${iss} does not match ${issuer}`);
  }

  /**
   * @summary    Reject a provider error returned on the callback.
   * @param {URLSearchParams} params
   * @throws {AnointedSsoError} `access_denied` or `provider_error`
   */
  function requireNoProviderError(params) {
    const error = params.get("error");
    if (error !== null) {
      const description = params.get("error_description");
      const message = description === null ? error : `${error}: ${description}`;
      throw new AnointedSsoError(error === "access_denied" ? "access_denied" : "provider_error", message, { oauthError: error });
    }
  }

  /**
   * @summary    Return the authorization code from the callback, throwing when absent.
   * @param {URLSearchParams} params
   * @returns {string}
   */
  function requireCode(params) {
    const code = params.get("code");
    if (code === null || code === "") throw new AnointedSsoError("missing_code", "the callback has no code");
    return code;
  }

  /**
   * @summary    Refresh tokens (needs the `offline_access` scope). Each refresh returns a NEW refresh token.
   * @description
   *   `invalid_grant` means the user disconnected the app, was suspended, or the app was disabled: treat it
   *   as signed out (the error has code `token_exchange` and `oauthError: "invalid_grant"`).
   * @param {string} refreshToken
   * @param {{expectedSub?: string}} [opts]  When set, a returned ID token must name this `sub`.
   * @returns {Promise<{tokens: AnointedTokens, claims: Record<string, any> | null}>}
   */
  async function refresh(refreshToken, opts = {}) {
    if (typeof refreshToken !== "string" || refreshToken === "") throw new AnointedSsoError("config", "refreshToken is required");
    const doc = await discover();
    const raw = await postForm(doc.token_endpoint, { grant_type: "refresh_token", refresh_token: refreshToken }, "token_exchange");
    if (!isPlainObject(raw)) throw new AnointedSsoError("token_exchange", "the token response is not a JSON object");
    let claims = null;
    if (typeof raw.id_token === "string") {
      claims = await validateIdToken(raw.id_token, null);
      if (opts.expectedSub !== undefined && claims.sub !== opts.expectedSub) {
        throw new AnointedSsoError("id_token_invalid", "refreshed id_token names a different sub");
      }
    }
    return { tokens: normalizeTokens(raw), claims };
  }

  /**
   * @summary    Revoke a token (RFC 7009). Call it with the refresh token when the user signs out.
   * @param {string} token
   * @param {{tokenTypeHint?: "refresh_token" | "access_token"}} [opts]
   * @returns {Promise<void>}
   */
  async function revoke(token, opts = {}) {
    if (typeof token !== "string" || token === "") throw new AnointedSsoError("config", "token is required");
    const doc = await discover();
    if (typeof doc.revocation_endpoint !== "string") throw new AnointedSsoError("discovery", "provider has no revocation_endpoint");
    const tokenTypeHint = opts.tokenTypeHint === undefined ? "refresh_token" : opts.tokenTypeHint;
    await postForm(doc.revocation_endpoint, { token, token_type_hint: tokenTypeHint }, "http");
  }

  /**
   * @summary    Call UserInfo with an access token.
   * @param {string} accessToken
   * @returns {Promise<Record<string, any>>} Standard OIDC claims for the approved scopes.
   */
  async function fetchUserInfo(accessToken) {
    if (typeof accessToken !== "string" || accessToken === "") throw new AnointedSsoError("config", "accessToken is required");
    const doc = await discover();
    if (typeof doc.userinfo_endpoint !== "string") throw new AnointedSsoError("discovery", "provider has no userinfo_endpoint");
    const info = await requestJson(
      doc.userinfo_endpoint,
      { headers: { authorization: `Bearer ${accessToken}`, accept: "application/json" } },
      "http",
    );
    if (!isPlainObject(info) || typeof info.sub !== "string") throw new AnointedSsoError("http", "userinfo response has no sub");
    return info;
  }

  /**
   * @summary    The password we generated for a NEW user's account on your site (server only).
   * @description On a user's first ever "Sign in with Anointed Automation" to your app, we create a password for
   *   their account on YOUR site and show it to them once. Call this right after `handleCallback` when you create
   *   the local account, hash the result with your own password hasher and store that hash: never create an
   *   account with a null password. It can be taken exactly once and expires about 15 minutes after consent.
   *   Returns null for a returning user (or when it was already taken or expired). Needs `clientSecret`.
   * @param {string} sub The user's `sub` (from `handleCallback`'s `user.sub` / claims).
   * @returns {Promise<string | null>}
   */
  async function takeNewUserPassword(sub) {
    if (typeof sub !== "string" || sub === "") throw new AnointedSsoError("config", "sub is required");
    if (clientSecret === null) {
      throw new AnointedSsoError("config", "clientSecret is required to take a new user's password (server only)");
    }
    const url = `${issuer.replace(/\/+$/, "")}/api/oauth/partner-password`;
    const envelope = await postPartnerPassword(url, { clientId, clientSecret, subject: sub });
    if (envelope === null) return null;
    return requirePartnerPassword(envelope, url);
  }

  /**
   * @summary    POST to the partner-password endpoint and return the parsed envelope, or null on 404.
   * @description
   *   Transport failures, non-2xx responses (except 404) and unparseable 2xx bodies throw `http`.
   *   A 2xx body that carries no password is left to `requirePartnerPassword` to reject.
   * @param {string} url
   * @param {{clientId: string, clientSecret: string, subject: string}} body
   * @returns {Promise<Record<string, any> | null>}
   */
  async function postPartnerPassword(url, body) {
    let response;
    try {
      response = await fetchImpl(url, {
        method: "POST",
        headers: { "content-type": "application/json", accept: "application/json" },
        body: JSON.stringify(body),
      });
    } catch (err) {
      logError("client.getPartnerPassword", `The request to ${url} failed, so the call stops.`, err);
      throw new AnointedSsoError("http", `${url} request failed: ${err instanceof Error ? err.message : String(err)}`, {
        cause: err,
      });
    }
    if (response.status === 404) return null;
    const text = await response.text();
    if (!response.ok) {
      throw new AnointedSsoError("http", `${url} -> ${response.status}`, { status: response.status, bodySnippet: bodySnippet(text) });
    }
    let envelope;
    try {
      envelope = JSON.parse(text);
    } catch (err) {
      logError("client.getPartnerPassword", `The response from ${url} is not JSON (${text.length} chars), so the call stops; only the error type is logged because the parse message quotes the body.`, withoutMessage(err));
      // No snippet here: a 2xx body from this endpoint carries the new user's password, even when truncated.
      const type = response.headers.get("content-type");
      throw new AnointedSsoError("http", `${url} returned invalid JSON (${text.length} chars, content-type ${type === null ? "none" : type})`, {
        status: response.status,
        cause: err,
      });
    }
    return envelope;
  }

  /**
   * @summary    Extract the new user's password from the partner-password envelope, or throw.
   * @param {Record<string, any>} envelope
   * @param {string} url  The endpoint URL, for the error message.
   * @returns {string}
   */
  function requirePartnerPassword(envelope, url) {
    const data = isPlainObject(envelope) ? envelope.Data : undefined;
    const password = isPlainObject(data) ? data.Password : undefined;
    if (typeof password !== "string" || password === "") throw new AnointedSsoError("http", `${url} response has no password`);
    return password;
  }

  /**
   * @summary    The provider logout (end session) URL to send the browser to.
   * @param {{idTokenHint?: string, postLogoutRedirectUri?: string, state?: string}} [opts]
   * @returns {Promise<string>}
   */
  async function buildLogoutUrl(opts = {}) {
    const doc = await discover();
    if (typeof doc.end_session_endpoint !== "string") throw new AnointedSsoError("discovery", "provider has no end_session_endpoint");
    const url = new URL(doc.end_session_endpoint);
    url.searchParams.set("client_id", clientId);
    if (opts.idTokenHint !== undefined) url.searchParams.set("id_token_hint", opts.idTokenHint);
    if (opts.postLogoutRedirectUri !== undefined) {
      parseSecureUrl(opts.postLogoutRedirectUri, "postLogoutRedirectUri", "config");
      url.searchParams.set("post_logout_redirect_uri", opts.postLogoutRedirectUri);
    }
    if (opts.state !== undefined) url.searchParams.set("state", opts.state);
    return url.toString();
  }

  /**
   * @summary    Validate a back-channel Logout Token (OpenID Connect Back-Channel Logout 1.0).
   * @description
   *   Checks: RS256 signature via JWKS, header `typ: logout+jwt`, iss, aud/azp, iat recent (maxAgeSeconds
   *   plus skew) and not in the future, exp (when present) not passed, the back-channel logout event, no
   *   `nonce`, a `jti`, and `sub` and/or `sid`. Replay protection is the caller's job: remember each `jti`
   *   until its `exp` and answer 200 to a repeat without acting again.
   * @param {string} logoutToken  The `logout_token` form field.
   * @param {{maxAgeSeconds?: number}} [opts]  Default 300.
   * @returns {Promise<{sub: string | null, sid: string | null, jti: string, exp: number | null, claims: Record<string, any>}>}
   * @throws {AnointedSsoError} `logout_token_invalid` (answer 400) or `http` when the JWKS cannot be read (answer 5xx).
   */
  async function verifyLogoutToken(logoutToken, opts = {}) {
    const maxAgeSeconds = opts.maxAgeSeconds === undefined ? 300 : opts.maxAgeSeconds;
    try {
      return validateLogoutTokenClaims(await verifyWithJwks(logoutToken), maxAgeSeconds);
    } catch (err) {
      if (!wasReported(err)) logWarning("client.verifyLogoutToken", "The logout token was rejected, so the call stops.", err);
      if (err instanceof AnointedSsoError) throw err;
      throw new AnointedSsoError(
        "logout_token_invalid",
        `logout token rejected: ${err instanceof Error ? err.message : String(err)}`,
        { cause: err },
      );
    }
  }

  /**
   * @summary    Validate a verified Logout Token's claims against the back-channel logout spec.
   * @description
   *   Checks header typ, iss, aud/azp, iat freshness and age, exp, the back-channel logout event, no nonce,
   *   jti, and sub or sid. Throws a plain `Error` describing the first failed check; the caller converts it.
   * @param {{header: Record<string, any>, payload: Record<string, any>}} token
   * @param {number} maxAgeSeconds  Max age in seconds since issuance.
   * @returns {{sub: string | null, sid: string | null, jti: string, exp: number | null, claims: Record<string, any>}}
   * @throws {Error} When any check fails.
   */
  function validateLogoutTokenClaims(token, maxAgeSeconds) {
    const { header, payload } = token;
    requireLogoutHeader(header);
    requireLogoutIssuer(payload);
    assertAudience(payload, clientId);
    const now = clock();
    requireRecentIssuedAt(payload, now, maxAgeSeconds);
    requireExpiryNotPassed(payload, now);
    requireBackchannelLogoutEvent(payload);
    requireNoNonce(payload);
    requireJti(payload);
    return requireSubjectOrSession(payload);
  }

  /**
   * @summary    Require a verified Logout Token's header to carry `typ: logout+jwt`.
   * @param {{typ: string}} header
   * @throws {Error} When the header type is not `logout+jwt`.
   */
  function requireLogoutHeader(header) {
    if (header.typ !== "logout+jwt") throw new Error("typ is not logout+jwt");
  }

  /**
   * @summary    Require a verified Logout Token's issuer to equal the configured issuer.
   * @param {{iss: string}} payload
   * @throws {Error} When the issuer does not match.
   */
  function requireLogoutIssuer(payload) {
    if (payload.iss !== issuer) throw new Error(`iss ${String(payload.iss)} does not match ${issuer}`);
  }

  /**
   * @summary    Require a verified Logout Token's `iat` to be present, not in the future, and not too old.
   * @param {{iat: number}} payload
   * @param {number} now The current time in seconds.
   * @param {number} maxAgeSeconds  Max age in seconds since issuance.
   * @throws {Error} When `iat` is missing, in the future or older than the allowed age.
   */
  function requireRecentIssuedAt(payload, now, maxAgeSeconds) {
    if (typeof payload.iat !== "number") throw new Error("iat is missing");
    if (payload.iat - clockSkewSeconds > now) throw new Error("token was issued in the future");
    if (now - payload.iat > maxAgeSeconds + clockSkewSeconds) throw new Error("token is too old");
  }

  /**
   * @summary    Require a verified Logout Token's `exp`, when present, not to have passed.
   * @param {{exp?: number}} payload
   * @param {number} now The current time in seconds.
   * @throws {Error} When `exp` is not a number or has passed.
   */
  function requireExpiryNotPassed(payload, now) {
    if (payload.exp !== undefined && (typeof payload.exp !== "number" || now > payload.exp + clockSkewSeconds)) {
      throw new Error("token is expired");
    }
  }

  /**
   * @summary    Require a verified Logout Token to carry the back-channel logout event.
   * @param {{events: Record<string, unknown>}} payload
   * @throws {Error} When the event is missing or not an object.
   */
  function requireBackchannelLogoutEvent(payload) {
    if (!hasBackchannelLogoutEvent(payload.events)) throw new Error("events does not carry the back-channel logout event");
  }

  /**
   * @summary    Whether the payload's events object carries the back-channel logout event.
   * @param {unknown} events
   * @returns {boolean}
   */
  function hasBackchannelLogoutEvent(events) {
    return isPlainObject(events) && isPlainObject(events[BACKCHANNEL_LOGOUT_EVENT]);
  }

  /**
   * @summary    Require a verified Logout Token not to carry a `nonce` claim.
   * @param {{nonce?: unknown}} payload
   * @throws {Error} When the claim is present.
   */
  function requireNoNonce(payload) {
    if (Object.prototype.hasOwnProperty.call(payload, "nonce")) throw new Error("a logout token must not carry a nonce");
  }

  /**
   * @summary    Require a verified Logout Token to carry a non-empty `jti`.
   * @param {{jti: string}} payload
   * @throws {Error} When `jti` is missing or empty.
   */
  function requireJti(payload) {
    if (typeof payload.jti !== "string" || payload.jti === "") throw new Error("jti is missing");
  }

  /**
   * @summary    Require a verified Logout Token to carry `sub` or `sid`, and return its normalized claims.
   * @param {{sub?: unknown, sid?: unknown, jti: string, exp?: number}} payload
   * @returns {{sub: string | null, sid: string | null, jti: string, exp: number | null, claims: Record<string, any>}}
   * @throws {Error} When neither `sub` nor `sid` is present.
   */
  function requireSubjectOrSession(payload) {
    const sub = stringOrNull(payload.sub);
    const sid = stringOrNull(payload.sid);
    if (sub === null && sid === null) throw new Error("neither sub nor sid is present");
    return { sub, sid, jti: payload.jti, exp: typeof payload.exp === "number" ? payload.exp : null, claims: payload };
  }

  /**
   * @summary    The cookie (name, empty value, Max-Age 0) that clears the flow cookie.
   * @returns {{name: string, value: string, options: object}}
   */
  function clearFlowCookie() {
    return { name: cookieName, value: "", options: { ...cookieOptions, maxAge: 0 } };
  }

  /**
   * @summary    `Set-Cookie` header value that clears the flow cookie.
   * @returns {string}
   */
  function clearFlowCookieHeader() {
    return serializeCookie(cookieName, "", { ...cookieOptions, maxAge: 0 });
  }

  return Object.freeze({
    issuer,
    clientId,
    redirectUri,
    scope: scopes.join(" "),
    cookieName,
    discover,
    getJwks,
    createAuthorizeRequest,
    handleCallback,
    refresh,
    revoke,
    fetchUserInfo,
    takeNewUserPassword,
    buildLogoutUrl,
    verifyLogoutToken,
    decodeFlowCookie,
    validateReturnTo,
    resolveRedirectUri,
    clearFlowCookie,
    clearFlowCookieHeader,
  });
}

/**
 * @typedef {object} AnointedUser
 * @property {string} sub                     Stable Anointed Automation user id. Key your users on this.
 * @property {string | null} email            Verified email only, trimmed and lowercase; null when absent or
 *                                            unverified. The raw claim is `claims.email`.
 * @property {boolean} emailVerified
 * @property {string | null} name             Needs the `profile` scope.
 * @property {string | null} preferredUsername Needs the `profile` scope.
 * @property {string | null} givenName        Needs the `profile` scope.
 * @property {string | null} familyName       Needs the `profile` scope.
 * @property {string | null} picture          Needs the `profile` scope.
 * @property {string | null} sid              The grant id that back-channel logout names.
 */

/**
 * @typedef {object} AnointedTokens
 * @property {string | null} accessToken
 * @property {string | null} idToken
 * @property {string | null} refreshToken  Present with the `offline_access` scope.
 * @property {string | null} tokenType
 * @property {string | null} scope
 * @property {number | null} expiresAt     Seconds since the epoch.
 */

/** @typedef {ReturnType<typeof createAnointedClient>} AnointedClient */

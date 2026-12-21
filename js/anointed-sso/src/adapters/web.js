// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Web-standard (Request -> Response) route handlers. One adapter covers every fetch-style runtime:
// Next.js App Router route handlers, Base44 / Deno `Deno.serve`, Cloudflare Workers, Bun, Hono.

import { AnointedSsoError } from "../errors.js";
import { parseCookieHeader } from "../cookies.js";
import { defaultFailureStatus, describeError, levelOf, requireOnSignedIn, resolveLogger, validateCommonOptions } from "./options.js";

/**
 * @summary    Copy a Response so headers are mutable, and append one Set-Cookie value.
 * @param {Response} response
 * @param {string} setCookie
 * @returns {Response}
 */
function withSetCookie(response, setCookie) {
  if (!(response instanceof Response)) throw new AnointedSsoError("config", "handlers must return a Response");
  const headers = new Headers(response.headers);
  headers.append("set-cookie", setCookie);
  return new Response(response.body, { status: response.status, statusText: response.statusText, headers });
}

/**
 * @summary    The response sent when sign-in fails and no `onError` was supplied. Never leaks the cause.
 * @description 502 when the provider or the network to it failed (`http`, `discovery`), 400 otherwise.
 * @param {unknown} err
 * @returns {Response}
 */
function defaultErrorResponse(err) {
  return new Response("Sign in with Anointed Automation failed. Please try again.", {
    status: defaultFailureStatus(err),
    headers: { "content-type": "text/plain; charset=utf-8", "cache-control": "no-store" },
  });
}

/** Largest back-channel logout body read; a logout token is a few KiB, so anything bigger is refused (413). */
const MAX_LOGOUT_BODY_BYTES = 64 * 1024;

/**
 * @summary    Read a request body as UTF-8 text, stopping once it passes `limit` bytes.
 * @param {Request} request
 * @param {number} limit
 * @returns {Promise<string | null>} the text, or null when the body is larger than `limit`
 */
async function readCappedText(request, limit) {
  const declared = Number(request.headers.get("content-length"));
  if (Number.isFinite(declared) && declared > limit) return null;
  if (request.body === null) return "";
  const reader = request.body.getReader();
  const chunks = [];
  let size = 0;
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    size += value.length;
    if (size > limit) {
      await reader.cancel();
      return null;
    }
    chunks.push(value);
  }
  const bytes = new Uint8Array(size);
  let offset = 0;
  for (const chunk of chunks) {
    bytes.set(chunk, offset);
    offset += chunk.length;
  }
  return new TextDecoder().decode(bytes);
}

/**
 * @summary    Build start / callback / back-channel logout handlers for a fetch-style runtime.
 * @param {import("../client.js").AnointedClient} client
 * @param {object} [options]
 * @param {(result: Awaited<ReturnType<import("../client.js").AnointedClient["handleCallback"]>>, request: Request) => Response | Promise<Response>} [options.onSignedIn]
 *   Required by `callback` only. Create YOUR session from `result.user.sub` and return the response
 *   (usually a redirect to `result.returnTo`). The flow cookie is cleared for you.
 * @param {(error: unknown, request: Request) => Response | Promise<Response>} [options.onError]
 *   Default: a plain 400 (502 when the provider failed). Branch on `error.code` (see AnointedSsoError); never echo `error.message` to users.
 * @param {(level: "warn" | "error", message: string, details: Record<string, unknown>) => void} [options.logger]
 *   Receives every failure (before `onError` runs): "warn" for user-caused codes, "error" for the rest. Default: the console.
 * @param {(logout: Awaited<ReturnType<import("../client.js").AnointedClient["verifyLogoutToken"]>>, request: Request) => void | Promise<void>} [options.onLogout]
 *   Enables `backchannelLogout`: end every session for `logout.sub` / `logout.sid`, skip a repeated `jti`.
 * @param {string} [options.returnToParam]  Query parameter `start` reads the return target from. Default `returnTo`.
 * @returns {{start: (request: Request) => Promise<Response>, callback: (request: Request) => Promise<Response>, backchannelLogout: ((request: Request) => Promise<Response>) | undefined}}
 */
export function createWebHandlers(client, options = {}) {
  const returnToParam = validateCommonOptions(options);
  const onError = options.onError === undefined ? defaultErrorResponse : options.onError;
  const logger = resolveLogger(options);

  /**
   * @summary    Record a sign-in failure, then answer it through `onError`.
   * @param {string} step
   * @param {unknown} err
   * @param {Request} request
   * @returns {Promise<Response>}
   */
  async function logAndFail(step, err, request) {
    logger(levelOf(err), `anointed-sso ${step} failed`, describeError(err));
    return onError(err, request);
  }

  /**
   * @summary    GET handler: redirect to Anointed Automation and set the flow cookie.
   * @description `?returnTo=` (or `returnToParam`) is carried through when the client accepts it as safe.
   * @param {Request} request
   * @returns {Promise<Response>}
   */
  async function start(request) {
    try {
      const returnTo = new URL(request.url).searchParams.get(returnToParam);
      const auth = await client.createAuthorizeRequest(returnTo === null ? { request } : { returnTo, request });
      return new Response(null, {
        status: 302,
        headers: { location: auth.url, "set-cookie": auth.setCookieHeader, "cache-control": "no-store" },
      });
    } catch (err) {
      return logAndFail("start", err, request);
    }
  }

  /**
   * @summary    GET handler on the registered redirect URI: validate, exchange, hand off to `onSignedIn`.
   * @param {Request} request
   * @returns {Promise<Response>}
   */
  async function callback(request) {
    requireOnSignedIn(options);
    const clear = client.clearFlowCookieHeader();
    try {
      const cookieValue = parseCookieHeader(request.headers.get("cookie"))[client.cookieName];
      const result = await client.handleCallback({ url: request.url, cookieValue, request });
      return withSetCookie(await options.onSignedIn(result, request), clear);
    } catch (err) {
      return withSetCookie(await logAndFail("callback", err, request), clear);
    }
  }

  /**
   * @summary    POST handler for the registered back-channel logout URI.
   * @description 200 when processed, 400 for an invalid token, 500 when JWKS or `onLogout` failed (we retry).
   * @param {Request} request
   * @returns {Promise<Response>}
   */
  async function backchannelLogout(request) {
    const noStore = { "cache-control": "no-store" };
    let logoutToken;
    try {
      const body = await readCappedText(request, MAX_LOGOUT_BODY_BYTES);
      if (body === null) {
        logger("warn", "anointed-sso back-channel logout body too large", { limitBytes: MAX_LOGOUT_BODY_BYTES, answered: 413 });
        return new Response(null, { status: 413, headers: noStore });
      }
      logoutToken = new URLSearchParams(body).get("logout_token");
    } catch (err) {
      logger("warn", "anointed-sso back-channel logout body unreadable", { ...describeError(err), answered: 400 });
      return new Response(null, { status: 400, headers: noStore });
    }
    if (logoutToken === null || logoutToken === "") return new Response(null, { status: 400, headers: noStore });
    let verified;
    try {
      verified = await client.verifyLogoutToken(logoutToken);
    } catch (err) {
      const status = err instanceof AnointedSsoError && err.code === "logout_token_invalid" ? 400 : 500;
      logger(levelOf(err), "anointed-sso back-channel logout verify failed", { ...describeError(err), answered: status });
      return new Response(null, { status, headers: noStore });
    }
    try {
      await options.onLogout(verified, request);
    } catch (err) {
      logger("error", "anointed-sso onLogout handler threw", { jti: verified.jti, ...describeError(err) });
      return new Response(null, { status: 500, headers: noStore });
    }
    return new Response(null, { status: 200, headers: noStore });
  }

  return { start, callback, backchannelLogout: options.onLogout === undefined ? undefined : backchannelLogout };
}

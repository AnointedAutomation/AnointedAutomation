// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Web-standard 302 redirect helper shared by every kit adapter.

import { AnointedSsoError } from "./errors.js";

/**
 * @summary    Build a 302 redirect Response, resolving a path against the request URL.
 * @description `target` is required (no default): pass `result.returnTo` after choosing your own landing page.
 * @param {Request} request
 * @param {string} target                 Path or absolute URL. The SSO client already validated `returnTo`.
 * @param {string[]} [setCookies]         Full `Set-Cookie` header values to append.
 * @returns {Response}
 */
export function redirectTo(request, target, setCookies = []) {
  if (typeof target !== "string" || target === "") {
    throw new AnointedSsoError("config", "redirectTo needs a non-empty target");
  }
  const headers = new Headers({ location: new URL(target, request.url).toString(), "cache-control": "no-store" });
  for (const cookie of setCookies) headers.append("set-cookie", cookie);
  return new Response(null, { status: 302, headers });
}

// Jesus is King ✝️

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared helpers for the anointed-sso tests.

import crypto from "node:crypto";

/**
 * @summary    Build a `logoutToken` helper for the fake provider.
 * @description
   Returns a function that signs a valid back-channel Logout Token for the fake provider, with optional
   claim overrides and an optional JOSE header (default `typ: logout+jwt`).
 * @param {{idp: object, issuer: string, clientId: string, event: string}} deps
 * @returns {(patch?: object, header?: object) => string}
 */
export function makeLogoutToken({ idp, issuer, clientId, event }) {
  return function logoutToken(patch = {}, header = { typ: "logout+jwt" }) {
    const now = Math.floor(Date.now() / 1000);
    return idp.sign(
      {
        iss: issuer,
        aud: clientId,
        iat: now,
        exp: now + 120,
        jti: crypto.randomUUID(),
        sub: "4kT9xQ2mZ",
        sid: "grant-1",
        events: { [event]: {} },
        ...patch,
      },
      header,
    );
  };
}

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared helpers for the client and options test suites: a factory that wires a client to
// the fake provider, and an assertion that a promise rejects with a coded error.

import assert from "node:assert/strict";
import { AnointedSsoError, createAnointedClient } from "../../src/index.js";
import { CLIENT_ID, CLIENT_SECRET, REDIRECT_URI } from "./fakeIdp.js";

/**
 * @summary    A client wired to the fake provider.
 * @param {object} idp
 * @param {object} [overrides]
 * @returns {ReturnType<typeof createAnointedClient>}
 */
export function makeClient(idp, overrides = {}) {
  return createAnointedClient({
    issuer: idp.issuer,
    clientId: CLIENT_ID,
    clientSecret: CLIENT_SECRET,
    redirectUri: REDIRECT_URI,
    ...overrides,
  });
}

/**
 * @summary    Assert a promise rejects with an AnointedSsoError of the given code.
 * @param {Promise<unknown>} promise
 * @param {string} code
 * @returns {Promise<void>}
 */
export async function rejectsWith(promise, code) {
  await assert.rejects(promise, (err) => {
    assert.ok(err instanceof AnointedSsoError, `expected AnointedSsoError, got ${err}`);
    assert.equal(err.code, code, err.message);
    return true;
  });
}

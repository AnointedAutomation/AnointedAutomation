// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared fake-provider lifecycle for the client and options test suites: each call returns an
// isolated kit (start, close, reset) so suites do not share a provider instance.

import { startFakeIdp } from "./fakeIdp.js";

const CLAIMS = {
  email: "jane@example.com",
  email_verified: true,
  name: "Jane D",
  preferred_username: "janed",
};

/**
 * @summary    Creates an isolated fake-provider lifecycle kit for one test file.
 * @returns {{start: () => Promise<object>, close: () => Promise<void>, reset: () => void, get idp: () => object}}
 */
export function useFakeIdp() {
  let idp;
  return {
    async start() {
      idp = await startFakeIdp();
      return idp;
    },
    async close() {
      await idp.close();
    },
    reset() {
      idp.state.claims = { ...CLAIMS };
      idp.state.tokenError = null;
    },
    get idp() {
      return idp;
    },
  };
}

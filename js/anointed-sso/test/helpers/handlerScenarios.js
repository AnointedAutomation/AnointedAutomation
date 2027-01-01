// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared scenarios for the Next.js, Nuxt and SvelteKit handler test suites, so the same flow is not
// copied into each package while each suite still runs its own adapter.

import assert from "node:assert/strict";
import { after } from "node:test";
import { BACKCHANNEL_LOGOUT_EVENT, createAnointedClient } from "../../src/index.js";
import { CLIENT_ID, CLIENT_SECRET, REDIRECT_URI, startFakeIdp } from "./fakeIdp.js";
import { makeLogoutToken } from "./logoutToken.js";

/**
 * @summary    Start the fake provider and build the client and logout-token helper shared by the adapter suites.
 * @returns {Promise<{idp: object, client: object, logoutToken: (patch?: object, header?: object) => string}>}
 */
export async function startAdapterFixture() {
  const idp = await startFakeIdp();
  const client = createAnointedClient({ issuer: idp.issuer, clientId: CLIENT_ID, clientSecret: CLIENT_SECRET, redirectUri: REDIRECT_URI });
  const logoutToken = makeLogoutToken({ idp, issuer: idp.issuer, clientId: CLIENT_ID, event: BACKCHANNEL_LOGOUT_EVENT });
  return { idp, client, logoutToken };
}

/**
 * @summary    Start the shared fixture and close the fake provider after the calling test file ends.
 * @returns {Promise<{idp: object, client: object, logoutToken: (patch?: object, header?: object) => string}>}
 */
export async function useAdapterFixture() {
  const fixture = await startAdapterFixture();
  after(() => fixture.idp.close());
  return fixture;
}

/**
 * @summary    Wrap a URL and init in a standard Web Request.
 * @param {string} url
 * @param {RequestInit} [init]
 * @returns {Request}
 */
export function requestInput(url, init) {
  return new Request(url, init);
}

/**
 * @summary    Run the start -> provider -> callback flow and return the callback response and its input.
 * @param {object} options
 * @param {object} options.idp
 * @param {object} options.handlers
 * @param {(url: string, init?: RequestInit) => any} options.toInput
 * @param {string} options.startUrl
 * @returns {Promise<{res: Response, callbackInput: any}>}
 */
export async function completeStartCallback({ idp, handlers, toInput, startUrl }) {
  const startRes = await handlers.start(toInput(startUrl));
  assert.equal(startRes.status, 302);
  const flowCookie = startRes.headers.getSetCookie()[0].split(";")[0];
  const callbackUrl = await idp.authorize(startRes.headers.get("location"));
  const callbackInput = toInput(callbackUrl, { headers: { cookie: flowCookie } });
  const res = await handlers.callback(callbackInput);
  return { res, callbackInput };
}

/**
 * @summary    Assert the callback response redirects to /orders and sets the app session cookie while clearing the flow cookie.
 * @param {Response} res
 * @returns {void}
 */
export function assertSignedInRedirect(res) {
  assert.equal(res.status, 302);
  assert.equal(res.headers.get("location"), "http://localhost:3000/orders");
  const cookies = res.headers.getSetCookie();
  assert.ok(cookies.some((c) => c.startsWith("app_session=4kT9xQ2mZ")));
  assert.ok(cookies.some((c) => c.startsWith("aa_sso_flow=") && /Max-Age=0|Expires=/i.test(c)));
}

/**
 * @summary    Assert returnToParam renames the start query parameter across the start and callback hop.
 * @param {object} options
 * @param {Function} options.createHandlers
 * @param {object} options.idp
 * @param {(url: string, init?: RequestInit) => any} options.toInput
 * @param {object} options.client
 * @param {Function} options.redirectTo
 * @returns {Promise<void>}
 */
export async function assertReturnToParam({ createHandlers, idp, toInput, client, redirectTo }) {
  const seen = [];
  const handlers = createHandlers({
    client,
    onSignedIn: (result, request) => {
      seen.push(result.returnTo);
      return redirectTo(request, "/");
    },
    returnToParam: "next",
  });
  await completeStartCallback({ idp, handlers, toInput, startUrl: "http://localhost:3000/start?next=/billing" });
  assert.deepEqual(seen, ["/billing"]);
}

/**
 * @summary    Assert a callback without a flow cookie goes to onError, or a plain 400 when none is given.
 * @param {object} options
 * @param {Function} options.createHandlers
 * @param {(url: string, init?: RequestInit) => any} options.toInput
 * @param {object} options.client
 * @param {Function} options.redirectTo
 * @param {string} options.url
 * @returns {Promise<void>}
 */
export async function assertCallbackWithoutFlowCookie({ createHandlers, toInput, client, redirectTo, url }) {
  const errors = [];
  const custom = createHandlers({
    client,
    onSignedIn: (_r, request) => redirectTo(request, "/"),
    onError: (err) => {
      errors.push(err.code);
      return new Response("nope", { status: 401 });
    },
  });
  assert.equal((await custom.callback(toInput(url))).status, 401);
  assert.equal(errors.length, 1);
  const plain = createHandlers({ client, onSignedIn: (_r, request) => redirectTo(request, "/") });
  assert.equal((await plain.callback(toInput(url))).status, 400);
}

/**
 * @summary    Assert backchannelLogout verifies the token, calls onLogout and rejects bad tokens with 400.
 * @param {object} options
 * @param {Function} options.createHandlers
 * @param {(url: string, init?: RequestInit) => any} options.toInput
 * @param {object} options.client
 * @param {Function} options.redirectTo
 * @param {Function} options.logoutToken
 * @param {string} options.url
 * @returns {Promise<void>}
 */
export async function assertBackchannelLogout({ createHandlers, toInput, client, redirectTo, logoutToken, url }) {
  const notices = [];
  const handlers = createHandlers({
    client,
    onSignedIn: (_r, request) => redirectTo(request, "/"),
    onLogout: (logout) => {
      notices.push(logout.sub);
    },
  });
  const post = (body) =>
    handlers.backchannelLogout(toInput(url, { method: "POST", headers: { "content-type": "application/x-www-form-urlencoded" }, body }));
  assert.equal((await post(`logout_token=${logoutToken()}`)).status, 200);
  assert.deepEqual(notices, ["4kT9xQ2mZ"]);
  assert.equal((await post("logout_token=garbage")).status, 400);
  assert.equal((await post("")).status, 400);
}

/**
 * @summary    Assert the factory rejects the common invalid options and any adapter-specific extras with a config error.
 * @param {Function} createHandlers
 * @param {object} client
 * @param {unknown[]} [extraOptions]
 * @returns {void}
 */
export function assertInvalidOptions(createHandlers, client, extraOptions = []) {
  const invalid = [
    undefined,
    { onSignedIn: () => {} },
    { client: {}, onSignedIn: () => {} },
    { client },
    { client, onSignedIn: () => {}, returnToParam: "" },
    ...extraOptions,
  ];
  for (const options of invalid) {
    assert.throws(() => createHandlers(options), { code: "config" });
  }
}

/**
 * @summary    Assert redirectTo resolves against the request, appends cookies and rejects an empty target.
 * @param {Function} redirectTo
 * @param {string} callbackPath
 * @returns {void}
 */
export function assertRedirectTo(redirectTo, callbackPath) {
  const res = redirectTo(new Request(`https://app.example${callbackPath}`), "/home", ["a=1", "b=2"]);
  assert.equal(res.status, 302);
  assert.equal(res.headers.get("location"), "https://app.example/home");
  assert.deepEqual(res.headers.getSetCookie(), ["a=1", "b=2"]);
  assert.throws(() => redirectTo(new Request("https://app.example/"), ""), { code: "config" });
}

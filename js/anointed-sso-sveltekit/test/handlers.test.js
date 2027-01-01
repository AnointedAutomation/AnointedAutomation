// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Handlers and the handle hook against the fake provider from the core kit's tests, driven with standard Request objects.

import { test } from "node:test";
import assert from "node:assert/strict";
import { createAnointedHandle, createAnointedHandlers, redirectTo } from "../src/index.js";
import * as scenarios from "../../anointed-sso/test/helpers/handlerScenarios.js";

const { idp, client, logoutToken } = await scenarios.useAdapterFixture();
const signedIn = (result, request) => redirectTo(request, result.returnTo === null ? "/" : result.returnTo, [`app_session=${result.user.sub}; Path=/; HttpOnly`]);

test("start -> provider -> callback signs in, passes the client to onSignedIn and clears the flow cookie", async () => {
  let seenClient = null;
  const handlers = createAnointedHandlers({ client, onSignedIn: (r, req, ctx) => { seenClient = ctx.client; return signedIn(r, req); } });
  const { res } = await scenarios.completeStartCallback({
    idp,
    handlers,
    toInput: scenarios.requestInput,
    startUrl: "http://localhost:5173/auth/anointed/start?returnTo=/orders",
  });
  scenarios.assertSignedInRedirect(res);
  assert.equal(seenClient, client);
});

test("callback without a flow cookie goes to onError, default 400 otherwise", async () => {
  await scenarios.assertCallbackWithoutFlowCookie({
    createHandlers: createAnointedHandlers,
    toInput: scenarios.requestInput,
    client,
    redirectTo,
    url: "http://localhost:5173/auth/anointed/callback?code=x&state=y",
  });
});

test("backchannelLogout verifies the token and calls onLogout; bad token is 400", async () => {
  await scenarios.assertBackchannelLogout({
    createHandlers: createAnointedHandlers,
    toInput: scenarios.requestInput,
    client,
    redirectTo,
    logoutToken,
    url: "http://localhost:5173/x",
  });
});

test("logout and backchannelLogout throw a config error when their callback is missing", async () => {
  const handlers = createAnointedHandlers({ client, onSignedIn: signedIn });
  await assert.rejects(() => handlers.logout(new Request("http://localhost:5173/x", { method: "POST" })), { code: "config" });
  await assert.rejects(() => handlers.backchannelLogout(new Request("http://localhost:5173/x", { method: "POST" })), { code: "config" });
});

test("logout runs onSignOut with the client", async () => {
  const handlers = createAnointedHandlers({ client, onSignedIn: signedIn, onSignOut: (req, ctx) => { assert.equal(ctx.client, client); return redirectTo(req, "/", ["app_session=; Path=/; Max-Age=0"]); } });
  const res = await handlers.logout(new Request("http://localhost:5173/auth/anointed/logout", { method: "POST" }));
  assert.equal(res.status, 302);
  assert.deepEqual(res.headers.getSetCookie(), ["app_session=; Path=/; Max-Age=0"]);
});

test("options are validated up front", () => {
  scenarios.assertInvalidOptions(createAnointedHandlers, client, [{ client, onSignedIn: () => {}, onSignOut: 5 }]);
});

test("handle hook routes the four paths and passes everything else to resolve", async () => {
  const calls = [];
  const handlers = createAnointedHandlers({ client, onSignedIn: signedIn, onLogout: () => {}, onSignOut: (req) => redirectTo(req, "/") });
  const handle = createAnointedHandle({ handlers, basePath: "/auth/anointed" });
  const resolve = () => { calls.push("resolve"); return new Response("page"); };
  const run = (method, path) => { const request = new Request(`http://localhost:5173${path}`, { method }); return handle({ event: { request, url: new URL(request.url) }, resolve }); };

  assert.equal((await run("GET", "/auth/anointed/start")).status, 302);
  assert.equal((await run("POST", "/auth/anointed/logout")).status, 302);
  assert.equal((await run("POST", "/auth/anointed/backchannel-logout")).status, 400);
  assert.equal((await run("GET", "/auth/anointed/callback")).status, 400);
  assert.equal(calls.length, 0);
  assert.equal(await (await run("GET", "/dashboard")).text(), "page");
  assert.equal(await (await run("GET", "/auth/anointed/logout")).text(), "page");
  assert.equal(await (await run("POST", "/auth/anointed/start")).text(), "page");
  assert.equal(calls.length, 3);
});

test("createAnointedHandle validates its options", () => {
  const handlers = createAnointedHandlers({ client, onSignedIn: signedIn });
  assert.throws(() => createAnointedHandle(undefined), { code: "config" });
  assert.throws(() => createAnointedHandle({ basePath: "/a" }), { code: "config" });
  assert.throws(() => createAnointedHandle({ handlers, basePath: "a" }), { code: "config" });
  assert.throws(() => createAnointedHandle({ handlers, basePath: "/a/" }), { code: "config" });
  assert.throws(() => createAnointedHandle({ handlers }), { code: "config" });
});

test("redirectTo resolves against the request, appends cookies and rejects an empty target", () => {
  const res = redirectTo(new Request("https://app.example/auth/anointed/callback"), "/home", ["a=1", "b=2"]);
  assert.equal(res.headers.get("location"), "https://app.example/home");
  assert.deepEqual(res.headers.getSetCookie(), ["a=1", "b=2"]);
  assert.throws(() => redirectTo(new Request("https://app.example/"), ""), { code: "config" });
});

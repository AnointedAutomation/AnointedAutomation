// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The three route handlers against the fake provider from the core kit's tests, driven with standard Request objects.

import { test } from "node:test";
import assert from "node:assert/strict";
import { redirectTo } from "@anointedautomation/sso";
import { createAnointedRouteHandlers } from "../src/index.js";
import * as scenarios from "../../anointed-sso/test/helpers/handlerScenarios.js";

const { idp, client, logoutToken } = await scenarios.useAdapterFixture();

test("start -> provider -> callback signs in, passes the client to onSignedIn and clears the flow cookie", async () => {
  let seenContextClient = null;
  const handlers = createAnointedRouteHandlers({
    client,
    onSignedIn: (result, request, context) => {
      seenContextClient = context.client;
      return redirectTo(request, result.returnTo === null ? "/" : result.returnTo, [`app_session=${result.user.sub}; Path=/; HttpOnly`]);
    },
  });
  const { res } = await scenarios.completeStartCallback({
    idp,
    handlers,
    toInput: scenarios.requestInput,
    startUrl: "http://localhost:3000/api/auth/anointed/start?returnTo=/orders",
  });
  scenarios.assertSignedInRedirect(res);
  assert.equal(seenContextClient, client);
});

test("returnToParam renames the start query parameter", async () => {
  await scenarios.assertReturnToParam({ createHandlers: createAnointedRouteHandlers, idp, toInput: scenarios.requestInput, client, redirectTo });
});

test("callback without a flow cookie goes to onError, with the default 400 when none is given", async () => {
  await scenarios.assertCallbackWithoutFlowCookie({
    createHandlers: createAnointedRouteHandlers,
    toInput: scenarios.requestInput,
    client,
    redirectTo,
    url: "http://localhost:3000/api/auth/anointed/callback?code=x&state=y",
  });
});

test("backchannelLogout verifies the token and calls onLogout; bad token is 400", async () => {
  await scenarios.assertBackchannelLogout({
    createHandlers: createAnointedRouteHandlers,
    toInput: scenarios.requestInput,
    client,
    redirectTo,
    logoutToken,
    url: "http://localhost:3000/api/auth/anointed/backchannel-logout",
  });
});

test("backchannelLogout throws a config error when onLogout is missing", async () => {
  const handlers = createAnointedRouteHandlers({ client, onSignedIn: (_r, request) => redirectTo(request, "/") });
  await assert.rejects(() => handlers.backchannelLogout(new Request("http://localhost:3000/x", { method: "POST" })), { code: "config" });
});

test("options are validated up front", () => {
  scenarios.assertInvalidOptions(createAnointedRouteHandlers, client);
});

test("redirectTo resolves against the request, appends cookies and rejects an empty target", () => {
  const res = redirectTo(new Request("https://app.example/api/auth/anointed/callback"), "/home", ["a=1", "b=2"]);
  assert.equal(res.status, 302);
  assert.equal(res.headers.get("location"), "https://app.example/home");
  assert.deepEqual(res.headers.getSetCookie(), ["a=1", "b=2"]);
  assert.throws(() => redirectTo(new Request("https://app.example/"), ""), { code: "config" });
});

// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Public entry point of @anointedautomation/sso. Server only.

export {
  ANOINTED_ISSUER,
  BACKCHANNEL_LOGOUT_EVENT,
  DEFAULT_SCOPE,
  JWKS_REFETCH_COOLDOWN_SECONDS,
  createAnointedClient,
  safeReturnTo,
} from "./client.js";
export { AnointedSsoError } from "./errors.js";
export { parseCookieHeader, serializeCookie } from "./cookies.js";
export { buildStartUrl, requireStartUrl } from "./startUrl.js";
export { createWebHandlers } from "./adapters/web.js";
export { validateAnointedClient } from "./adapters/options.js";
export { redirectTo } from "./redirect.js";
export { createExpressHandlers } from "./adapters/express.js";
export { setLogger, resetLogger } from "./log.js";

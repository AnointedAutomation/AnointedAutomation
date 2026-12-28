// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Public entry point of @anointedautomation/sso-next. Server only: import it from route handlers, never from
// a client component. All OpenID Connect work is done by @anointedautomation/sso; this package only shapes it
// for the Next.js App Router.

export { createAnointedRouteHandlers } from "./routeHandlers.js";
export { redirectTo } from "@anointedautomation/sso";

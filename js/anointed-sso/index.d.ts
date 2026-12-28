// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Type definitions for @anointedautomation/sso. Server only.

/** `https://api.anointedautomation.net/` */
export declare const ANOINTED_ISSUER: string;
/** `openid email`. Add `profile` only if you need the user's name or username. */
export declare const DEFAULT_SCOPE: string;
/** `http://schemas.openid.net/event/backchannel-logout` */
export declare const BACKCHANNEL_LOGOUT_EVENT: string;

export type AnointedSsoErrorCode =
  | "config"
  | "discovery"
  | "flow_missing"
  | "flow_expired"
  | "state_mismatch"
  | "access_denied"
  | "provider_error"
  | "issuer_mismatch"
  | "missing_code"
  | "token_exchange"
  | "id_token_invalid"
  | "email_not_verified"
  | "logout_token_invalid"
  | "redirect_uri_rejected"
  | "http";

export declare class AnointedSsoError extends Error {
  constructor(code: AnointedSsoErrorCode, message: string, details?: { status?: number; oauthError?: string; bodySnippet?: string; cause?: unknown });
  readonly name: "AnointedSsoError";
  /** Stable code to branch on. */
  readonly code: AnointedSsoErrorCode;
  /** HTTP status from the provider, when there was one. */
  readonly status?: number;
  /** OAuth `error` value, e.g. `invalid_grant`. */
  readonly oauthError?: string;
  /** Start of the provider's error response body (one line, at most 300 chars), for logs only. */
  readonly bodySnippet?: string;
}

/**
 * Receives every adapter failure before `onError` runs: "warn" for user-caused codes (stale tab, declined consent),
 * "error" for configuration, provider or network failures. Default: the console.
 */
export type AnointedSsoLogger = (level: "warn" | "error", message: string, details: Record<string, unknown>) => void;

export interface AnointedClientConfig {
  /** `https://api.anointedautomation.net/` (use ANOINTED_ISSUER). */
  issuer: string;
  /** `aa_<your key id>`. */
  clientId: string;
  /**
   * Server only. Never in a browser or mobile bundle. Not needed to START a sign-in; the code exchange,
   * refresh and revoke throw a `config` error without it.
   */
  clientSecret?: string;
  /**
   * The exact registered callback URL, or a function of the request (the web adapter passes the `Request`,
   * the Express adapter the node request) so one client can serve several hosts. Every value must be https.
   * The kit also accepts http on localhost for a local test provider; Anointed Automation registers https
   * callbacks only.
   */
  redirectUri: string | ((request: any) => string);
  /** When set, every redirect URI (static, per request or per call) must be exactly one of these. */
  allowedRedirectUris?: string[];
  /**
   * Origins an absolute `returnTo` may point at: `https://www.example.com`, `https://*.example.com` (any
   * subdomain, not the bare domain), `http://localhost:3000`. Default: same-site paths only.
   */
  allowedReturnOrigins?: string[];
  /** Custom approval of an absolute `returnTo` (still https only, http only for localhost, no credentials). */
  isAllowedReturnTo?: (url: URL) => boolean;
  /** Space separated, must include `openid`. Default `openid email`. */
  scope?: string;
  /** Default: true when the scope includes `email`. */
  requireVerifiedEmail?: boolean;
  /** Default `aa_sso_flow`. */
  cookieName?: string;
  /** Default `/`. */
  cookiePath?: string;
  /** Default: host-only cookie. */
  cookieDomain?: string;
  /** Default 600. */
  flowTtlSeconds?: number;
  /** Default 60. */
  clockSkewSeconds?: number;
  /** Discovery and JWKS cache lifetime. Default 3600. */
  metadataTtlSeconds?: number;
  /** Default `globalThis.fetch`. */
  fetch?: typeof fetch;
  /** Clock in seconds since the epoch (tests). */
  now?: () => number;
}

export interface AnointedUser {
  /** Stable Anointed Automation user id. Key your users on this, never on email. */
  sub: string;
  /** Verified email only, trimmed and lowercase; null when absent or unverified. Raw claim: `claims.email`. */
  email: string | null;
  emailVerified: boolean;
  /** Needs the `profile` scope. */
  name: string | null;
  /** Needs the `profile` scope. */
  preferredUsername: string | null;
  /** Needs the `profile` scope. */
  givenName: string | null;
  /** Needs the `profile` scope. */
  familyName: string | null;
  /** Needs the `profile` scope. */
  picture: string | null;
  /** The grant id that back-channel logout names. */
  sid: string | null;
}

export interface AnointedTokens {
  accessToken: string | null;
  idToken: string | null;
  /** Present with the `offline_access` scope. */
  refreshToken: string | null;
  tokenType: string | null;
  scope: string | null;
  /** Seconds since the epoch. */
  expiresAt: number | null;
}

export interface CookieOptions {
  path: string;
  maxAge: number;
  httpOnly: boolean;
  secure: boolean;
  sameSite: "Lax" | "Strict" | "None";
  domain?: string;
}

export interface AuthorizeRequest {
  /** Redirect the browser here. */
  url: string;
  state: string;
  /** The redirect URI this flow uses (resolved and validated). */
  redirectUri: string;
  /** Set this cookie on the redirect response. */
  cookie: { name: string; value: string; options: CookieOptions };
  /** The same cookie as a ready `Set-Cookie` header value. */
  setCookieHeader: string;
}

export interface CallbackResult {
  user: AnointedUser;
  claims: Record<string, unknown>;
  tokens: AnointedTokens;
  /** The validated return target passed to `createAuthorizeRequest` (a path, or an allowlisted URL), or null. */
  returnTo: string | null;
}

export interface LogoutNotice {
  sub: string | null;
  sid: string | null;
  /** Remember it until `exp` and ignore repeats. */
  jti: string;
  exp: number | null;
  claims: Record<string, unknown>;
}

export interface FlowCookie {
  state: string;
  nonce: string;
  verifier: string;
  createdAt: number;
  returnTo: string | null;
}

export interface AnointedClient {
  readonly issuer: string;
  readonly clientId: string;
  /** The static redirect URI, or null when `redirectUri` is a function. */
  readonly redirectUri: string | null;
  readonly scope: string;
  readonly cookieName: string;
  discover(opts?: { force?: boolean }): Promise<Record<string, unknown>>;
  getJwks(opts?: { force?: boolean }): Promise<{ keys: Array<Record<string, unknown>> }>;
  createAuthorizeRequest(opts?: {
    returnTo?: string;
    prompt?: string;
    loginHint?: string;
    extraParams?: Record<string, string>;
    /** This call's redirect URI (validated; overrides the configured one). */
    redirectUri?: string;
    /** Passed to a `redirectUri` function. */
    request?: unknown;
  }): Promise<AuthorizeRequest>;
  handleCallback(input: {
    url?: string;
    query?: URLSearchParams | Record<string, string>;
    cookieValue: string | undefined;
    /** Must equal the redirect URI used at start. */
    redirectUri?: string;
    /** Passed to a `redirectUri` function. */
    request?: unknown;
  }): Promise<CallbackResult>;
  refresh(refreshToken: string, opts?: { expectedSub?: string }): Promise<{ tokens: AnointedTokens; claims: Record<string, unknown> | null }>;
  revoke(token: string, opts?: { tokenTypeHint?: "refresh_token" | "access_token" }): Promise<void>;
  fetchUserInfo(accessToken: string): Promise<Record<string, unknown> & { sub: string }>;
  /** The password we generated for a NEW user's account on your site; null for a returning user. Server only; take it once and store your own hash. */
  takeNewUserPassword(sub: string): Promise<string | null>;
  buildLogoutUrl(opts?: { idTokenHint?: string; postLogoutRedirectUri?: string; state?: string }): Promise<string>;
  verifyLogoutToken(logoutToken: string, opts?: { maxAgeSeconds?: number }): Promise<LogoutNotice>;
  decodeFlowCookie(value: unknown): FlowCookie | null;
  /** The safe return target (same-site path or allowlisted absolute URL), or null. */
  validateReturnTo(value: unknown): string | null;
  /** The validated redirect URI for a request (the static one when `redirectUri` is a string). */
  resolveRedirectUri(request?: unknown): string;
  clearFlowCookie(): { name: string; value: string; options: CookieOptions };
  clearFlowCookieHeader(): string;
}

export declare function createAnointedClient(config: AnointedClientConfig): AnointedClient;
export declare function safeReturnTo(
  value: unknown,
  options?: { allowedReturnOrigins?: string[]; isAllowedReturnTo?: (url: URL) => boolean },
): string | null;
export declare function parseCookieHeader(header: string | null | undefined): Record<string, string>;
export declare function serializeCookie(name: string, value: string, options: CookieOptions): string;

/**
 * Validate the `startUrl` option. Fail fast: there is no default start route.
 * @throws {Error} when `startUrl` is not a non-empty string
 */
export declare function requireStartUrl(startUrl: unknown): string;

/**
 * Build the URL of the start route with `?returnTo=<target>` when a target is given.
 * Keeps existing query parameters and any hash. A relative `startUrl` stays relative.
 * @param startUrl Path or absolute URL of the server's start route.
 * @param [returnTo] Where to land after sign-in. Omit for none.
 * @param [returnToParam] Query parameter the server reads. Must match the server's `returnToParam`. Default `returnTo`.
 */
export declare function buildStartUrl(startUrl: string, returnTo?: string | null, returnToParam?: string): string;

export interface WebHandlerOptions {
  /**
   * Required by `callback` only (it throws a `config` error without one). Create YOUR session from
   * `result.user.sub` and return the response. The flow cookie is cleared for you.
   */
  onSignedIn?: (result: CallbackResult, request: Request) => Response | Promise<Response>;
  /** Default: a generic 400 (502 when the provider failed). Branch on `error.code`; never show `error.message` to users. */
  onError?: (error: unknown, request: Request) => Response | Promise<Response>;
  /** Where failures are recorded. Default: the console. */
  logger?: AnointedSsoLogger;
  /** Enables `backchannelLogout`. */
  onLogout?: (logout: LogoutNotice, request: Request) => void | Promise<void>;
  /** Query parameter `start` reads the return target from. Default `returnTo`. */
  returnToParam?: string;
}

export interface WebHandlers {
  start(request: Request): Promise<Response>;
  callback(request: Request): Promise<Response>;
  backchannelLogout: ((request: Request) => Promise<Response>) | undefined;
}

/** Request -> Response handlers for Next.js App Router, Base44 / Deno, Cloudflare Workers, Bun, Hono. */
export declare function createWebHandlers(client: AnointedClient, options?: WebHandlerOptions): WebHandlers;

/** Validate that a value is an Anointed client (fail fast). Throws an `AnointedSsoError` with code `config` when it is not. */
export declare function validateAnointedClient(client: unknown): void;

/** Build a 302 redirect `Response`, resolving `target` against `request.url`. Appends any `setCookies`. */
export declare function redirectTo(request: Request, target: string, setCookies?: string[]): Response;

/** Minimal shapes of the node:http / Express request and response the Express adapter uses. */
export interface NodeRequestLike {
  url?: string;
  originalUrl?: string;
  headers: { cookie?: string } & Record<string, unknown>;
  body?: unknown;
  [Symbol.asyncIterator](): AsyncIterator<Uint8Array | string>;
}

export interface NodeResponseLike {
  statusCode: number;
  getHeader(name: string): unknown;
  setHeader(name: string, value: string | string[]): unknown;
  end(chunk?: string): unknown;
}

export interface ExpressHandlerOptions<Req extends NodeRequestLike = NodeRequestLike, Res extends NodeResponseLike = NodeResponseLike> {
  /** Required by `callback` only (it throws a `config` error without one). Create YOUR session and respond. */
  onSignedIn?: (result: CallbackResult, req: Req, res: Res) => void | Promise<void>;
  /** Default: a generic 400 (502 when the provider failed). Branch on `error.code`; never show `error.message` to users. */
  onError?: (error: unknown, req: Req, res: Res) => void | Promise<void>;
  /** Where failures are recorded. Default: the console. */
  logger?: AnointedSsoLogger;
  /** Enables `backchannelLogout`. */
  onLogout?: (logout: LogoutNotice, req: Req) => void | Promise<void>;
  /** Query parameter `start` reads the return target from. Default `returnTo`. */
  returnToParam?: string;
}

export interface ExpressHandlers<Req extends NodeRequestLike = NodeRequestLike, Res extends NodeResponseLike = NodeResponseLike> {
  start(req: Req, res: Res): Promise<void>;
  callback(req: Req, res: Res): Promise<void>;
  backchannelLogout: ((req: Req, res: Res) => Promise<void>) | undefined;
}

/** Handlers for Express or plain node:http. No cookie-parser or body-parser needed. */
export declare function createExpressHandlers<Req extends NodeRequestLike = NodeRequestLike, Res extends NodeResponseLike = NodeResponseLike>(
  client: AnointedClient,
  options?: ExpressHandlerOptions<Req, Res>,
): ExpressHandlers<Req, Res>;

/** The sink of the kit's own log lines (token, cookie and URL failures the kit handles or rethrows). Default: the console. */
export type AnointedSsoCoreLogger = (level: "warning" | "error", id: string, message: string, cause?: unknown) => void;
/** Routes the log lines of the kit to another sink. */
export declare function setLogger(logger: AnointedSsoCoreLogger): void;
/** Puts the default console logger back. */
export declare function resetLogger(): void;

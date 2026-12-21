# AnointedAutomation.APIMiddlewares

Jesus is King ✝️

ASP.NET Core middleware and filters for protecting small APIs: API key authentication, an in memory IP blacklist, automatic banning of clients that probe for endpoints that do not exist, and recent request tracking.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.APIMiddlewares.svg)](https://www.nuget.org/packages/AnointedAutomation.APIMiddlewares) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.APIMiddlewares.svg)](https://www.nuget.org/packages/AnointedAutomation.APIMiddlewares)

## Address privacy in middleware logs

Bot defense, blacklist, failed request tracking and client address diagnostics use keyed address tokens for correlation. The random key stays in memory and changes on process restart. Treat tokens as pseudonymous data. Enforcement and ban storage still use the actual address. Ban store and resolver failure messages include the exception type and stack without copying provider-supplied exception text.

## Installation

```bash
dotnet add package AnointedAutomation.APIMiddlewares
```

- Target framework: `net10.0`
- Framework reference: `Microsoft.AspNetCore.App` (ASP.NET Core shared framework)
- Dependencies:
  - [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging)

## Quick start

```csharp
using System;
using AnointedAutomation.APIMiddleware;
using Microsoft.AspNetCore.Builder;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
WebApplication app = builder.Build();

// Reject blacklisted IPs with 403 before anything else runs.
app.UseMiddleware<IPBlacklistMiddleware>();

// Count 404/401/403 responses per IP in a sliding window and ban repeat offenders for a limited time.
// Every option is required (no defaults); Validate() throws at startup when one is missing.
app.UseMiddleware<InvalidEndpointTrackerMiddleware>(new InvalidEndpointTrackerOptions
{
    AttemptWindow = TimeSpan.FromMinutes(10),
    MaxAttemptsPerWindow = 10,
    AuthCookieName = "my-auth-cookie",
    BanDuration = TimeSpan.FromMinutes(15),
    RepeatBanMultiplier = 2,
    MaxBanDuration = TimeSpan.FromHours(24)
});

// Require an API key header on everything under /api (constant-time comparison).
app.UseMiddleware<ApiKeyAuthMiddleware>(
    "X-Api-Key",                                          // header name
    Environment.GetEnvironmentVariable("MY_API_KEY"),     // expected key
    "/api");                                              // protected path prefix

// Track endpoint hits for five minutes.
app.UseMiddleware<EndpointAccessMiddleware>();

app.MapControllers();
app.Run();
```

Note the namespace: the code lives in `AnointedAutomation.APIMiddleware` (singular), even though the package id is `AnointedAutomation.APIMiddlewares`.

## API overview

### Middleware (`AnointedAutomation.APIMiddleware`)

| Type | What it does |
|---|---|
| `ApiKeyAuthMiddleware` | Constructor `(RequestDelegate next, string headerName, string expectedKey, string protectedPathPrefix)`. Requests whose path starts with the prefix must send the header with the exact key or get `401`. Uses `CryptographicOperations.FixedTimeEquals`. Also exposes `static bool IsAuthorized(string presentedKey, byte[] expectedKey)`. The prefix must start with `/`. Since 1.2.0 a null or empty `expectedKey` throws `ArgumentException` when the pipeline is built, so a missing key crashes at startup instead of answering `401` to every request. |
| `IPBlacklistMiddleware` | Returns `403` for any client IP in `IPBlacklist`. Also owns the shared middleware log buffer: `static AddLog(LogMessage)`, `static GetLogs()`, `static ClearLogs()`, and the static events `LogAdded` and `LogCleared`. |
| `InvalidEndpointTrackerMiddleware` | Returns `403` for blacklisted IPs. After the rest of the pipeline runs, records a failed attempt for a `404` with an empty body (except `/`), a `401` or a `403`. A `401` or `403` for a request that carried an `Authorization` header or the `AuthCookieName` cookie is not counted, and neither is a `403` this library produced itself. Failures are counted per IP in a sliding window; `MaxAttemptsPerWindow` inside `AttemptWindow` bans the IP for `BanDuration`, multiplied by `RepeatBanMultiplier` for each repeat ban up to `MaxBanDuration`. Idle IPs are evicted. A path ending in `.env` is the one permanent ban. Constructor: `(RequestDelegate next, InvalidEndpointTrackerOptions options)`. `static ClearFailedAttempts()` resets counts and offense history. |
| `InvalidEndpointTrackerOptions` | `AttemptWindow`, `MaxAttemptsPerWindow`, `AuthCookieName`, `BanDuration`, `RepeatBanMultiplier`, `MaxBanDuration`. No defaults; `Validate()` throws `InvalidOperationException` for a missing or unusable value. Section name `InvalidEndpointTracker`. |
| `EndpointAccessMiddleware` | Pass only the next delegate to EndpointAccessMiddleware. Remove timeout, cleanMem and disposal calls. Request tracking still uses a five-minute window. |

### Filters (`AnointedAutomation.APIMiddleware.Filters`)

| Type | What it does |
|---|---|
| `ApiKeyAttribute` | `[ApiKey]` action filter for controllers or actions. Reads the header name from the `API_KEY_NAME` environment variable and the expected key from `API_KEY`; a missing or wrong key returns `401` and logs a fixed message without client data. |

### Objects (`AnointedAutomation.APIMiddleware.Objects`)

| Type | What it does |
|---|---|
| `IPBlacklist` | Static in memory blacklist: `AddBannedIP(string ip, string reason)` (permanent), `AddBannedIP(string ip, string reason, TimeSpan duration)` (expires; a repeat call only lengthens), `RemoveBannedIP(string ip)` (raises `IPUnbanned`), `Remove(string ip)` (immediate, no event), `ReplaceAll(IEnumerable<BannedIP>)` (atomic swap for a refresher that reloads the shared list; skips expired bans and entries for loopback, private, link-local or unknown addresses, raises no event), `RemoveExpired()`, `IsIPBlocked(string ipAddress)`, `GetBlockReason(string ipAddress)`, `ClearBlacklist()`, and the events `IPBanned` (`EventHandler<BannedIP>`) and `IPUnbanned` (`EventHandler<string>`). |
| `BannedIP` | `_id`, `Ipv4`, `Ipv6`, `Reason`. Handy as a persistence shape for bans. |

### Utility (`AnointedAutomation.APIMiddleware.Utility`)

| Type | What it does |
|---|---|
| `ApiUtility` | `GetClientPublicIPAddress(HttpContext)` and `GetClientPublicIPAddress(ActionExecutingContext)`, each also with a `clientIpHeader` argument. `X-Forwarded-For` is read only when the socket peer is a trusted proxy (see [Client IP header](#client-ip-header-behind-a-host-edge)), and then the right-most hop that is not a trusted proxy wins; a forwarded claim of a loopback, private or link-local address is ignored and the peer is used. When a client IP header is set it reads only that header. Loopback, private, link-local and unspecified addresses are never the client: they return `198.51.100.255`, are never banned, and are logged with the request path and the header values. |

## Using the `[ApiKey]` filter

```csharp
using AnointedAutomation.APIMiddleware.Filters;
using Microsoft.AspNetCore.Mvc;

[ApiKey]
[ApiController]
[Route("[controller]")]
public class SecureController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok("Secure data");
}
```

Required environment variables:

```
API_KEY_NAME=X-Api-Key
API_KEY=your-secret-key
```

`ApiKeyAuthMiddleware` is the newer option: it takes its values as arguments instead of reading environment variables, and compares keys in constant time.

## Honeypot and bot defense

### Nothing is on by default

Do not assume BotDefense works out of the box. Installing the package and calling `UseBotDefense()` does nothing until you configure it. Every switch and its default:

| Setting | Default |
|---|---|
| `BotDefense.Enabled` | `false` (master switch; nothing below runs while it is off) |
| `HoneypotPaths.Enabled` | `false` |
| `HoneypotPaths.Secrets` (`.env*`, `.git`, `.aws`, `.svn`, `.vscode`, `.DS_Store`) | `true`, but only matters once `HoneypotPaths.Enabled` is on |
| `HoneypotPaths.WordPress` | `false` |
| `HoneypotPaths.Php` | `false` |
| `HoneypotPaths.Recon` | `false` |
| `HoneypotPaths.ZipBombOneIn` (zip bomb die) | `0` (off). Set `3` for 1 in 3, `5` for 1 in 5. Only reachable once honeypots are on and `Secrets` is on |
| `UserAgent.Enabled` | `false` |
| `RateLimit.Enabled` | `false` |

Read these before you switch things on:

- The ban store is IN MEMORY unless you register your own `IBanStore`. Bans are lost on restart and are not shared across instances. Register your own before `AddBotDefense` for durable, shared bans.
- WARNING: the `WordPress` and `Php` categories ban real visitors on sites that serve WordPress or PHP (`/wp-login.php`, `/wp-content`, `info.php` are legitimate there). Turn them on only when your site serves none of those paths, and use `Exclude` for the rare route you do serve.
- The client IP must come from a trusted forwarded header (`ClientIp.TrustedProxies` or `ClientIp.TrustedProxyProviders`). Without it, behind a proxy or CDN the "client" is your proxy, and the first honeypot hit can ban the proxy and lock out everyone. Never-ban guards for CDN edges and private ranges help, but do not replace configuring `ClientIp`.
- Every block is logged at Warning with a process-local address token, the rule and the path (no silent drops).

Minimal `appsettings.json`: Secrets honeypots only (a hit on `.env`, `.git` and similar bans the IP):

```json
{
  "BotDefense": {
    "Enabled": true,
    "HoneypotPaths": { "Enabled": true },
    "ClientIp": { "TrustedProxyProviders": [ "Cloudflare" ], "HonorCfConnectingIp": true }
  }
}
```

Fuller example (all categories, zip bomb, User-Agent rules, rate limits), only for a site that serves no PHP or WordPress:


### Middleware: honeypot routes, User-Agent rules, rate limits

```json
{
  "BotDefense": {
    "Enabled": true,
    "ExemptPaths": [ "/health" ],
    "HoneypotPaths": { "Enabled": true, "Secrets": true, "WordPress": true, "Php": true, "Recon": true, "ZipBombOneIn": 3, "BanDuration": "1.00:00:00" },
    "UserAgent": { "Enabled": true, "BlockEmpty": false },
    "RateLimit": {
      "Enabled": true,
      "PerIpLimit": 300,
      "PerIpWindow": "00:01:00",
      "Routes": [ { "PathPrefix": "/api/auth", "Limit": 10, "Window": "00:05:00" } ]
    },
    "ClientIp": { "TrustedProxyProviders": [ "Cloudflare" ], "HonorCfConnectingIp": true }
  }
}
```

```csharp
using AnointedAutomation.APIMiddleware.BotDefense;

builder.Services.AddBotDefense(builder.Configuration.GetSection("BotDefense"));
app.UseBotDefense();
```

- Order: exempt paths, verified crawlers, ban check, honeypot routes, User-Agent rules, rate limits.
- `UserAgent.GoodCrawlers` REPLACES the built-in defaults (leave it empty to use them); the honeypot `Paths`, `FileNames` and `Exclude` lists do not replace anything (see below).
- Honeypot routes are grouped in categories, each with its own toggle under `HoneypotPaths` (all inactive until `HoneypotPaths.Enabled`): `Secrets` (ON by default: names `.env*` prefix match so `.env.local` and `.env.production` too, `.git`, `.aws`, `.svn`, `.vscode`, `.DS_Store` as any segment at any depth); `WordPress` (OFF: `/wp-admin`, `/wp-login.php`, `/xmlrpc.php`, `/wp-content`, `/wp-includes`, `wlwmanifest.xml`); `Php` (OFF: `/phpmyadmin`, `/cgi-bin`, `info.php`, `phpinfo.php`, and the `style.php` and `zwso.php` shells); `Recon` (OFF: `/actuator`, `/debug/default/view`, `/v2/_catalog`, `/ecp`, `/server-status`). The last three are off because PHP and WordPress sites serve those; turn them on when yours does not. Your own `Paths` (prefixes starting with `/`) and `FileNames` (any segment; a trailing `*` is a prefix match) are ADDED to the enabled categories, never a replacement, and `Exclude` (path prefixes) is applied last and always wins, for the one route of a category you do serve (for example `/wp-content/uploads`). A hit bans that IP for `BanDuration` and answers `ResponseStatus` (403) with the JSON `{"success":false,"message":"...","statusCode":403}`; the first-hit message is `HoneypotPaths.FirstBanMessage` (default "Thou shalt not covet thy neighbor's credentials. Banned."). Paths match by segment, so `/wp-administrator` is not a hit. `config.json` is deliberately not a default. Only enable this on routes your own site never uses.
- Banned IPs: every later request from a banned IP is answered `403` JSON, alternating (not random) through `ReturnMessages` (defaults "Forgiven? Yes. Unbanned? No. Go and sin no more." and "We turned the other cheek. That one is blocked too."; a list you set replaces them).
- Never banned: addresses inside a CDN edge range (Cloudflare, Fastly, CloudFront; `HoneypotPaths.NeverBanCdnEdges`, on by default), your own `HoneypotPaths.NeverBanNetworks` CIDRs, and loopback, private, link-local and carrier-grade NAT addresses. A CDN edge seen as the client is not the visitor, so banning it would lock out everyone behind it; the hit is answered and logged but not banned. Set `ClientIp.TrustedProxyProviders` so the real visitor is what gets banned.
- Zip bomb: when an IP banned by a Secrets-category honeypot hit (never a manual ban, never a ban from another category) makes ANY later request, whatever path it asks for now, a die is rolled (`HoneypotPaths.ZipBombOneIn`; the default 0 keeps it off, set 3 for 1 in 3) and a hit is answered `200` with a generated zip (one `.env` entry of `ZipBombExpandedBytes` zeros, default 512 MiB, about 0.5 MB on the wire) instead of the 403. Losing the roll gets the alternating 403 message. The first (banning) hit never gets it. It is built in code at startup and cached; no binary is stored in the repo.
- User-Agent rules: blocks a built-in list of scanner tools (sqlmap, nikto, nmap, masscan, nuclei and similar; generic clients such as curl and python-requests are deliberately not listed), your own `BlockedFragments`, and optionally an empty User-Agent. `GoodCrawlers` (Googlebot, Bingbot, Applebot, YandexBot, Baiduspider by default: the search engines of the crawler catalog shared with AnointedAutomation.SEO's robots.txt policy, so both read one list) pass every rule, honeypots and bans included, only after reverse DNS confirms them (the PTR name must end in the crawler's documented domain and resolve forward to the same IP; results are cached for 12 hours, at most 10,000 entries). A request that claims to be one but fails the check is blocked as spoofed. A DNS failure is logged at Warning and counts as unverified.
- Rate limits: fixed window per IP (`PerIpLimit`) and per route prefix (longest matching prefix wins). Over the limit returns `429` with `Retry-After`. The table is capped at 50,000 keys; when it is full of live windows, expired ones are swept (at most every 30 seconds), and new keys are admitted uncounted with a logged Warning rather than growing memory.
- Permanent bans: `HoneypotPaths.Permanent` (default false). When true the ban never expires and `BanDuration` is ignored; `IBanStore.BanAsync` receives `TimeSpan.MaxValue`, which a store must treat as never expiring (`InMemoryBanStore` stores `DateTimeOffset.MaxValue` without overflowing).
- Self-service unban link (opt-in, 2.1.0): set `UnbanRequestUrl` (absolute http(s) URL or a path starting with `/`; null = off, the default). The 403 for a banned IP (the first ban and every return visit) then answers the usual envelope plus two keys, `{"success":false,"message":"<the usual joke>","statusCode":403,"unbanRequestUrl":"<url>","note":"You may file exactly one unban request."}`, when the request path is under one of `UnbanLinkPaths` (prefixes by segment, for example `["/api"]`) or its `Accept` header contains `application/json`; every other request keeps the existing body. The secrets zip bomb die roll still wins. `UnbanRequestPath` (exact path starting with `/`, never the site root; null = none) is the one route a banned IP may still reach so it can file the request: ban enforcement and honeypot checks are skipped for it (User-Agent and rate-limit rules still apply). Enforcing "exactly one request" and doing the unban (`IBanStore.UnbanAsync`) is your endpoint's job.
  ```json
  "BotDefense": { "UnbanRequestUrl": "https://example.com/api/unban-request", "UnbanLinkPaths": [ "/api" ], "UnbanRequestPath": "/api/unban-request" }
  ```
- Trusted callers (opt-in, 3.1.0): set `TrustedCaller` in code (`services.Configure<BotDefenseOptions>(o => o.TrustedCaller = ...)` or `AddBotDefense(o => ...)`) to a `Func<HttpContext, Task<string?>>` that validates the request's own credentials (API key, session) and returns the caller id, or null. It is awaited only when a request would be blocked by an existing ban, would trip a honeypot, or would be counted by the tracker (any uncredentialed `404`, `401` or `403` response), and at most once per request (the result is cached in `HttpContext.Items`). A trusted caller is never banned: the ban is not enforced (logged at Warning with the caller id and IP) and a honeypot hit answers `404` with no ban and no zip bomb. A hook that throws is logged at Error and counts as untrusted (fail closed); a cancelled request rethrows. Do not allow-list IPs for partners on dynamic cloud addresses; trust the credentials instead. The same hook also covers `InvalidEndpointTrackerMiddleware` (a trusted caller's failures are not counted) and `IPBlacklistMiddleware` (its `IPBlacklist` ban is not enforced, logged at Warning), so register it once on `BotDefenseOptions` even when only the tracker is used.
- Ban store: `IBanStore` (`GetBanAsync`, `BanAsync`, `UnbanAsync`). The default `InMemoryBanStore` is per process and capped at 100,000 bans. For bans that survive restarts or are shared between instances, implement `IBanStore` (`BanAsync` receives the reason, `BanCategory` Unknown (0, not set), Manual, Honeypot (WordPress, Php, Recon, custom) or SecretsHoneypot, path and User-Agent; `BanRecord` carries them back with `CreatedAt` and `ExpiresAt` set by the store) over Mongo, Redis or any store and register it before `AddBotDefense`. If the store throws, the failure is logged at Error and `BlockWhenBanStoreFails` decides (false lets the request through, true answers `503`).
- Client IP and exempt paths follow the same trusted proxy rules as the IP allowlist.

### Form honeypot field and timing check

```csharp
builder.Services.AddFormBotGuard(options =>
{
    options.Enabled = true;
    options.HoneypotFieldName = "website";
    options.MinSubmitSeconds = 3;
    options.SigningKey = Environment.GetEnvironmentVariable("FORM_GUARD_KEY"); // at least 16 characters, from your secret store
});

// Render: put guard.CreateTimingToken() in a hidden "t" field, and a "website" input hidden with CSS.
// Submit:
FormBotCheckResult result = guard.Check(HttpContext, form["website"], form["t"]);
if (result != FormBotCheckResult.Ok)
{
    return Ok(new { success = true }); // fake success: the bot learns nothing. The attempt is already logged.
}
```

A filled honeypot field is a bot, a form submitted faster than `MinSubmitSeconds` is a bot, and a missing, forged (HMAC signed) or expired timing token counts as a bot when the timing check is on.

### Captcha verification

```csharp
builder.Services.AddCaptchaVerifier(options =>
{
    options.Provider = CaptchaProvider.ReCaptchaV3; // or Turnstile, HCaptcha
    options.SecretKey = Environment.GetEnvironmentVariable("CAPTCHA_SECRET");
    options.MinScore = 0.5;
});

CaptchaResult verdict = await captcha.VerifyAsync(token, remoteIp, cancellationToken);
if (!verdict.Success) { /* reject, verdict.Reason says why */ }
```

reCAPTCHA v3, Cloudflare Turnstile and hCaptcha share the same siteverify protocol, so `ICaptchaVerifier` covers all three. When the provider returns a score (reCAPTCHA v3 always does) it must be at or above `MinScore`. A provider outage, HTTP error or unreadable answer logs at Error and fails closed.

### Recommended: run InvalidEndpointTrackerMiddleware alongside BotDefense

BotDefense only reacts to the paths and clients you configure. `InvalidEndpointTrackerMiddleware` catches the rest: it counts `404`, anonymous `401` and anonymous `403` responses per IP in a sliding window and bans a repeat offender for a limited time, so a scanner probing paths no honeypot list names still gets banned. Register `IPBlacklistMiddleware` and `InvalidEndpointTrackerMiddleware` first (see Quick start) and `UseBotDefense()` after them. The two keep separate ban lists (`IPBlacklist` for the tracker, `IBanStore` for BotDefense).

### Sample durable IBanStore (MongoDB)

A shared store keeps bans across restarts and instances. This sketch uses the MongoDB driver: the IP is the document id, times are stored as BSON dates so a TTL index on `ExpiresAt` (create it through your database tooling, `expireAfterSeconds: 0`) removes expired bans, and a re-ban only ever extends `ExpiresAt` (`$max`). Call `MongoBanStore.RegisterClassMap()` once at startup, then register the store before `AddBotDefense`:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

public sealed class MongoBanStore : IBanStore
{
    private readonly IMongoCollection<BanRecord> _bans;

    public MongoBanStore(IMongoCollection<BanRecord> bans)
    {
        _bans = bans;
    }

    public static void RegisterClassMap()
    {
        BsonClassMap.RegisterClassMap<BanRecord>(map =>
        {
            map.AutoMap();
            map.SetIgnoreExtraElements(true);
            map.MapIdMember(b => b.Ip);
            map.MapMember(b => b.CreatedAt).SetSerializer(new DateTimeOffsetSerializer(BsonType.DateTime));
            map.MapMember(b => b.ExpiresAt).SetSerializer(new DateTimeOffsetSerializer(BsonType.DateTime));
        });
    }

    public async Task<BanRecord> GetBanAsync(string ip, CancellationToken cancellationToken)
    {
        // The TTL index removes expired rows lazily, so the filter must also check expiry.
        FilterDefinition<BanRecord> filter = Builders<BanRecord>.Filter.Eq(b => b.Ip, ip)
            & Builders<BanRecord>.Filter.Gt(b => b.ExpiresAt, DateTimeOffset.UtcNow);
        return await _bans.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task BanAsync(string ip, string reason, BanCategory category, string path, string userAgent, TimeSpan duration, CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        UpdateDefinition<BanRecord> update = Builders<BanRecord>.Update
            .Set(b => b.Reason, reason)
            .Set(b => b.Category, category)
            .Set(b => b.Path, path)
            .Set(b => b.UserAgent, userAgent)
            .SetOnInsert(b => b.CreatedAt, now)
            .Max(b => b.ExpiresAt, now + duration);
        await _bans.UpdateOneAsync(Builders<BanRecord>.Filter.Eq(b => b.Ip, ip), update, new UpdateOptions { IsUpsert = true }, cancellationToken);
    }

    public async Task UnbanAsync(string ip, CancellationToken cancellationToken)
    {
        await _bans.DeleteOneAsync(Builders<BanRecord>.Filter.Eq(b => b.Ip, ip), cancellationToken);
    }
}
```

## Web Bot Auth (signed agent requests)

Web Bot Auth verifies the HTTP Message Signature an automated agent sends (IETF Web Bot Auth draft). The signature must
cover `@authority` and `@target-uri`, carry `tag="web-bot-auth"` and a `created` parameter, and be no older than
`MaxSignatureAge`; `expires` and an optional nonce replay guard are honoured. The agent's public key comes from the key
directory named by `Signature-Agent`, fetched once and cached.

```csharp
services.AddWebBotAuth(options =>
{
    options.MaxSignatureAge = TimeSpan.FromMinutes(5);
    options.ReplayGuardEnabled = true;
});
services.AddWebBotAuthCrawlerVerifier(); // wraps ICrawlerVerifier; unsigned crawlers still use reverse DNS

// Or verify one request yourself:
WebBotAuthVerifier verifier = app.Services.GetRequiredService<WebBotAuthVerifier>();
WebBotAuthResult result = await verifier.VerifyAsync(WebBotAuthRequest.FromHttpRequest(context.Request));
if (result.verified) { /* the agent proved its identity */ }
```

ECDSA P-256/P-384/P-521 and RSA verify in the box. Ed25519/EdDSA is reported as unsupported because .NET has no public
Ed25519 implementation; register an `IWebBotAuthSignatureVerifier` for it. Outcomes are typed (`Verified`,
`InvalidSignature`, `Malformed`, `Unsigned`, `DirectoryUnavailable`, `UnsupportedAlgorithm`).

`AddWebBotAuthCrawlerVerifier` keeps the crawler verifier registered before it (reverse DNS by default): a request is
proved by its signature only when it carries `Signature-Input` and claims a crawler with mapped
`GoodCrawler.SignatureAgentOrigins`; every other claimed crawler (Googlebot, Bingbot and the rest do not sign) is still
checked by reverse DNS. The key directory client builds its own guarded `HttpClient`, so a host's `HttpClient`
registration is left alone. Nonces are kept per signer (agent origin plus key id), `ReplayCapacity` per signer, and for
no longer than the signature could be accepted (`created + MaxSignatureAge + ClockSkew`), whatever `expires` says.

## Persisting and observing bans

The blacklist is in memory and is lost on restart. Use the events to persist bans and reload them at startup:

```csharp
using System;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.Optimization.Logging;

IPBlacklist.IPBanned += (sender, banned) =>
    Console.WriteLine($"Banned {banned.Ipv4}: {banned.Reason}");

IPBlacklist.AddBannedIP("203.0.113.7", "Loaded from database");

IPBlacklistMiddleware.LogAdded += (sender, e) =>
    Console.WriteLine($"[{e.Log.messageType}] {e.Log.Message}");

IPBlacklistMiddleware.AddLog(LogMessage.Warning("Suspicious activity detected."));
```

Note that `IPBlacklistMiddleware.ClearLogs()` and `IPBlacklist.ClearBlacklist()` also remove every event subscriber, so call them only from tests. `BannedIP.ExpiresAt` is null for a permanent ban.

## IP allowlist (`IpAllowlistMiddleware`)

Blocks every request from an IP that is not on the allowlist (`403`, logged at Warning with the IP, method, path and reason). Off by default. Entries are single IPs or CIDR ranges, IPv4 and IPv6 (IPv4 must be a full dotted quad: short forms such as `10.1` are rejected at startup), and you can add provider presets for CDNs.

```json
{
  "IpAllowlist": {
    "Enabled": true,
    "Allowlist": [ "203.0.113.0/24", "2001:db8::/32" ],
    "Providers": [ "Cloudflare" ],
    "ExemptPaths": [ "/health", "/api/webhooks" ],
    "ClientIp": { "TrustedProxyProviders": [ "Cloudflare" ], "HonorCfConnectingIp": true },
    "RefreshEnabled": true,
    "RefreshInterval": "1.00:00:00"
  }
}
```

```csharp
using AnointedAutomation.APIMiddleware.Security;

builder.Services.AddIpAllowlist(builder.Configuration.GetSection("IpAllowlist"));
// or: builder.Services.AddIpAllowlist(options => { options.Enabled = true; options.Allowlist.Add("203.0.113.7"); });

app.UseIpAllowlist(); // first in the pipeline
```

- Enabled with an empty `Allowlist` and no `Providers`, an invalid entry or an unknown provider throws when `UseIpAllowlist()` runs, so a bad configuration crashes at startup instead of failing open or blocking everyone silently.
- `Allowlist` entries are matched against the resolved client IP. `Providers` presets are matched against the DIRECT peer: "accept only traffic that arrives through this CDN". With `Providers: ["Cloudflare"]` every request that comes through Cloudflare is allowed, whoever the visitor is, and a request that does not come from a Cloudflare address is blocked even if it forges a Cloudflare address in a header. Do not use `Providers` when you want to restrict which visitors get in; use `Allowlist` for that (with the CDN as a trusted proxy so the visitor's address is resolved).
- Provider presets (shipped ranges, with the source URL and fetch date in `Security/IpProviderPresets.Data.cs`):

| Preset | Official source |
|---|---|
| `Cloudflare` | https://www.cloudflare.com/ips-v4 and https://www.cloudflare.com/ips-v6 |
| `Fastly` | https://api.fastly.com/public-ip-list |
| `CloudFront` | https://ip-ranges.amazonaws.com/ip-ranges.json (service `CLOUDFRONT`) |

  Evaluated and not shipped: Google Cloud (`cloud.json` lists every Google Cloud customer address, not just the CDN, so it is far too broad for an allowlist), Akamai and Vercel (no official public range list found). Add those through `Allowlist` yourself.
- Scheduled refresh (`RefreshEnabled`, `RefreshInterval`, `RefreshTimeout`): the shipped list is the starting set; each interval the provider's published list is downloaded and swapped in only if the whole download parses. Any failure (network, HTTP status, malformed or empty list) is logged at Error with the exception and the last good list stays in use. It never empties the list and never allows everyone. The refresh covers both `Providers` and `ClientIp.TrustedProxyProviders`, so trusted proxy ranges do not go stale.
- Client IP: `X-Forwarded-For` and `CF-Connecting-IP` are honored only when the direct peer is in `ClientIp.TrustedProxies` or one of the `ClientIp.TrustedProxyProviders` ranges. `X-Forwarded-For` is read from the right, skipping trusted hops, so a client cannot forge an earlier entry. With no trusted proxies configured the headers are never used. A request with no resolvable client address is blocked. `CF-Connecting-IP` (with `HonorCfConnectingIp`) is believed only when the direct peer is a Cloudflare edge address (the Cloudflare ranges, refreshed when the `Cloudflare` preset is in use), never from another trusted proxy, which would pass a client's forged header straight through.
- Shared CDN ranges are shared: trusting a CDN preset such as `Fastly` or `CloudFront` as a proxy (or allowing it in `Providers`) means any customer of that CDN can put a service in front of your origin and supply whatever `X-Forwarded-For` it likes. Only trust a shared CDN's ranges when the origin also verifies the CDN is yours (an origin secret header, mutual TLS, or a private origin).
- `ExemptPaths` are path prefixes matched by segment, case-insensitively (`/health` matches `/health/live`, not `/healthz`).

## Client IP header behind a host edge

Some hosts put their own edge in front of your service, so the first `X-Forwarded-For` hop is the edge, not the visitor, and bans and records land on the wrong address. Those edges overwrite one header on every request with the real client address (`X-Real-IP`, for example). Name it once and every client IP read in the package uses it:

```csharp
builder.Services.AddClientIpHeader("X-Real-IP"); // process-wide: blacklist, tracker, BotDefense, form guard, allowlist, country block
builder.Services.AddTrustedProxies("10.0.0.0/8"); // read X-Forwarded-For only from these proxies
```

- It is opt-in. Without it nothing changes.
- Without either call, `X-Forwarded-For` is ignored: the socket peer is the client.
- When set, `X-Forwarded-For` and `CF-Connecting-IP` are never used for identity, and `ClientIp.TrustedProxies` is not consulted.
- The value is normalized: `::ffff:1.2.3.4` becomes `1.2.3.4`, brackets, ports and IPv6 scope ids are stripped.
- A missing or malformed header (or a list of addresses) logs a Warning, at most once per 5 minutes with the count held back, and the socket peer is used.
- Only set it when every request reaches the service through that edge: the header is believed as sent, so a client that reaches the service directly could forge it.
- `ClientIp.ClientIpHeader` (`ClientIpOptions`, available on `BotDefense`, `FormBotGuard`, `IpAllowlist` and `CountryBlock`) sets it for one section and overrides the process-wide value there. For the blacklist, the tracker and bot defense to agree, set it once with `AddClientIpHeader` (or `ClientIpHeaderSetting.Configure`) and leave the sections alone.
- Trusted proxies may also be registered the ASP.NET way, with `ForwardedHeadersOptions.KnownProxies` / `KnownIPNetworks` (`KnownNetworks` before .NET 10). Those count only when `AddTrustedProxies` was not called, and the framework's built-in loopback defaults never count, so an app that names no proxy still ignores `X-Forwarded-For`.
- A forwarding header that names a loopback, private, link-local or unspecified address is spoofed: it is never the client (the socket peer is), never banned, and is logged at Warning with the request path and a process-local token for the forwarding chain, at most once per 5 minutes. `IPBlacklist.ReplaceAll` drops such entries too, so a shared ban list cannot lock out localhost.

```json
"BotDefense": { "ClientIp": { "ClientIpHeader": "X-Real-IP" } }
```

## Notes

- The client IP comes from `X-Forwarded-For` only when the socket peer is a trusted proxy (`AddTrustedProxies`, or `ForwardedHeadersOptions.KnownProxies` / `KnownIPNetworks`); otherwise the socket peer is the client. A client IP header set with `AddClientIpHeader` replaces both.
- All state (blacklist, attempt counts, logs) is static and per process.

## Country blocking (`CountryBlockMiddleware`)

Blocks (`403`) requests by country of origin. Off by default. `Mode` and `UnknownCountry` have no default: when enabled you must choose them, so the behavior for unknown countries is always an explicit decision. Every block is logged at Warning with the IP, country and path.

```json
{
  "CountryBlock": {
    "Enabled": true,
    "Mode": "Block",
    "Countries": [ "RU", "KP" ],
    "UnknownCountry": "Allow",
    "ExemptPaths": [ "/health" ],
    "UseCfIpCountryHeader": true,
    "ClientIp": { "TrustedProxyProviders": [ "Cloudflare" ], "HonorCfConnectingIp": true }
  }
}
```

```csharp
using AnointedAutomation.APIMiddleware.Security;

builder.Services.AddCountryBlock(builder.Configuration.GetSection("CountryBlock"));
app.UseCountryBlock();
```

- `Mode`: `Block` blocks the listed countries; `AllowOnly` allows only the listed ones. `Countries` are ISO 3166-1 alpha-2 codes (case-insensitive). `UnknownCountry`: `Block` or `Allow`, for requests whose country cannot be determined (including a request with no client address and, until the first data load, every request).
- Data source: the public "delegated extended" statistics files that the five Regional Internet Registries publish (ARIN, RIPE NCC, APNIC, LACNIC, AFRINIC). No key, no account, and nothing is committed to this repository: the package downloads them at startup and then every `RefreshInterval` (7 days by default; `RetryInterval` 15 minutes while nothing has loaded). Set `DataUrls` to use mirrors: whatever you list there replaces the five defaults (leave it out to use the defaults). The lookup is built in memory (about 240k IPv4 and 55k IPv6 ranges, a couple of seconds to build). The country is where the registry allocated the block, which is coarser than commercial geolocation: it is good for blocking whole countries, not for finding a city, and a block can be used abroad.
- Failure handling: if any file fails to download or has no ranges, the whole refresh is discarded, logged at Error with the exception, and the last good data keeps serving. Until a first successful load the `UnknownCountry` setting decides.
- Other data sources considered: MaxMind GeoLite2 (free, but needs an account and license key to download, and its EULA restricts redistribution), DB-IP Lite (CC BY 4.0, needs attribution), IP2Location LITE (account and attribution). To use one, implement `ICountryLookup` (one method, `string Lookup(IPAddress)`), register it before `AddCountryBlock`, and set `DownloadRirData` to false. Keep any database file out of source control and point your implementation at its path from your own configuration.
- `UseCfIpCountryHeader`: behind Cloudflare, uses the `CF-IPCountry` header, but only when the direct peer is a trusted proxy (`ClientIp.TrustedProxies` or `TrustedProxyProviders`) AND a Cloudflare edge address (the refreshed Cloudflare list when `AddIpAllowlist` is registered, otherwise the ranges shipped with the package); from any other peer, including a trusted non-Cloudflare load balancer, the header is ignored. `XX` and `T1` mean unknown and fall back to the lookup.
- Client IP resolution, `ExemptPaths` and trusted proxy rules are the same as the IP allowlist (`ClientIp`, `ExemptPaths`). Loopback and private-network clients have no country and skip the check unless you set `AllowPrivateAddresses` to false.

## Nullable reference types (3.0.0)

Compiled with nullable reference types enabled (nullable was disabled before). Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. The full list is in [CHANGELOG.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.APIMiddlewares/CHANGELOG.md).

- `BanRecord.Ip`, `BanRecord.Reason`, `GoodCrawler.Name`, `GoodCrawler.UserAgentFragment` and `RouteRateLimit.PathPrefix` are `required`.
- `IBanStore.GetBanAsync` returns `Task<BanRecord?>`, and `ICountryLookup.Lookup` returns `string?`; implementers must change their signatures.
- `ClientIpResolver.Resolve` returns `IPAddress?`, and `ClientIpHeaderSetting.Current` is `string?`.
- Options that are validated at startup (`InvalidEndpointTrackerOptions.AuthCookieName`, `FormBotGuardOptions.SigningKey`, `CaptchaOptions.SecretKey`) are `string?`; `Validate()` still rejects a missing value.

## Related packages

- [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging): the `LogMessage` type used for the middleware log buffer.
- [AnointedAutomation.Objects.API](https://www.nuget.org/packages/AnointedAutomation.Objects.API): ASP.NET Core helpers such as the shared JSON casing convention.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue at [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues).

## Migrating to 6.0

- Replace `APIKeyAttribute` and `[APIKey]` with `ApiKeyAttribute` and `[ApiKey]`. Keep existing header names, environment keys and configuration.
- Call the static `ApiUtility` class in place of `APIUtility`.
- Replace `IpProviderPresets.Names` and `state.ProviderNames` with `IpProviderPresets.GetNames()` and `state.GetProviderNames()`. Both still return snapshots.
- Pass `new WebBotKeyIdentity(kid, alg)` as the last constructor argument of `WebBotAuthKey`. JWK members, signature checks, nonce expiry and provider order are unchanged.
- Ordinary hook failures retain their previous outcomes. Process-fatal exceptions propagate under the shared recovery policy.

## Data subject access

The optional handler returns the authenticated subject's own JSON export. Register a route in the host after configuring authentication and a policy that verifies the caller's identity and tenant. The library registers no routes automatically.

```csharp
using AnointedAutomation.APIMiddleware.Privacy;

app.MapGet("/me/data", (HttpContext context, AccountExportService exports) =>
    DataSubjectAccessHandler.HandleAsync<AccountExport>(
        context, exports.ReadForSubjectAsync, TimeSpan.FromSeconds(30)))
    .RequireAuthorization("VerifiedAccount");
```

The host supplies the example service and DTO. Its reader takes the validated claim issuer, subject and request cancellation token. Bind the reader to the authorized tenant, check ownership, and exclude credentials, internal fields and other people's data before returning the DTO. Return null to deny the export. Never resolve ownership from a query string or route ID.

Configure the identity provider to preserve the original `sub` claim with its validated issuer. The default local issuer is rejected. The provider must honor cancellation and return a task promptly. Both disconnects and the export deadline cancel the token and stop the wait. No authenticated identity returns 401. Multiple authenticated identities, missing or ambiguous subjects and denied exports return 403. Responses use `private, no-store`. Cancellation and provider failures propagate to the host. The host owns identity verification, audit records, legal response deadlines and delivery policy.

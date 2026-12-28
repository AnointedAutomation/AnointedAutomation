# Changelog: AnointedAutomation.APIMiddlewares

## 6.1.0

- Expose a public `TimeProvider` injection point on `InvalidEndpointTrackerMiddleware` via `InvalidEndpointTrackerOptions.TimeProvider` (nullable, defaults to `TimeProvider.System`), captured once in the constructor into the get-only `InvalidEndpointTrackerMiddleware.TimeProvider`. The same clock drives attempts, pruning, sweeps and offense tracking, so a tracker instance is isolated from other instances and from wall-clock time. `IPBlacklist.Time` is now internal; its time-dependent methods (`AddBannedIP`, `IsIPBlocked`, `GetBlockReason`, `RemoveExpired`, `ReplaceAll`) accept an optional `TimeProvider`.

## 6.0.0 (breaking)

- Replace [APIKey] and APIKeyAttribute with [ApiKey] and ApiKeyAttribute. Rejection logs omit client data. Key checks and unauthorized responses are unchanged.
- Call static ApiUtility methods directly. Replace Names and ProviderNames snapshot access with GetNames() and GetProviderNames().
- Group the key ID and algorithm in a WebBotKeyIdentity when constructing WebBotAuthKey. The wire values and verification rules are unchanged.

## 5.0.0

Breaking change. Replace registrations that pass timeout or cleanMem with `app.UseMiddleware<EndpointAccessMiddleware>();` before deployment. ASP.NET Core resolves extra arguments at startup. Direct callers pass only the next delegate. Remove disposal calls. Tracking still uses five minutes. The timer and forced collection are retired.

## 4.2.0

Additive: Web Bot Auth verification for signed agent requests (IETF Web Bot Auth HTTP Message Signatures draft).

- `WebBotAuthVerifier` verifies a request against the agent's published key directory. The signature must cover both `@authority` and `@target-uri`, carry `tag="web-bot-auth"` and a `created` parameter; `expires` is honoured and the age is capped by `WebBotAuthOptions.MaxSignatureAge`. An optional `WebBotAuthNonceGuard` rejects a replayed signature; nonces are kept per signer (agent origin plus key id) and never longer than `created + MaxSignatureAge + ClockSkew`, so a far-future `expires` cannot fill the guard and one signer cannot lock out another. Outcomes are typed (`Verified`, `InvalidSignature`, `Malformed`, `Unsigned`, `DirectoryUnavailable`, `UnsupportedAlgorithm`).
- `BclWebBotAuthSignatureVerifier` covers ECDSA P-256/P-384/P-521 and RSA PKCS#1 v1.5/PSS through the base class library. Ed25519/EdDSA is reported as unsupported because .NET has no public Ed25519 implementation; register an `IWebBotAuthSignatureVerifier` for it.
- `WebBotAuthKeyDirectoryClient` fetches and caches `/.well-known/http-message-signatures-directory`, and `WebBotAuthCrawlerVerifier` wraps the registered `ICrawlerVerifier` (reverse DNS by default). A signed request claiming a crawler with mapped `GoodCrawler.SignatureAgentOrigins` passes only when the verified agent origin is listed there, because a web bot signature proves the agent origin, not the User-Agent; an unsigned request, or a crawler with no mapped origin, is still verified by the wrapped verifier, so crawlers that do not sign keep working.
- Key-directory fetches are guarded by the same host guard as the SEO audit (one shared source). `WebBotAuthOptions.AllowPrivateHosts` (off by default) and `ResolveHost` control the guard, and `HttpWebBotAuthKeyDirectoryClient.CreateHttpClient` builds the guarded client. It resolves and validates the host before connecting, refuses private or unresolvable hosts and redirects, caps the body at `MaxKeyDirectoryBytes`, caches failures briefly, and records why in `LastFailure`.
- `BotDefenseOptions.DefaultGoodCrawlers()` is now built from the one crawler catalog shared with AnointedAutomation.SEO (`dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs`, a linked source file, so neither package references the other): the catalog's search engines, the same five as before (Googlebot, Bingbot, Applebot, YandexBot, Baiduspider) with the same User-Agent fragments and reverse DNS suffixes. The SEO robots.txt default reads the same list, so crawler verification and robots policy cannot drift. AI crawlers are never default good crawlers (#698).
- `WebBotAuthServiceCollectionExtensions.AddWebBotAuth` registers the directory client (with its own guarded `HttpClient`; the host's `HttpClient` registration is untouched), nonce guard and verifier.

## 4.1.0

- `X-Forwarded-For` is no longer trusted unless `AddTrustedProxies` lists the socket peer. When it does, the right-most hop that is not a trusted proxy is the client; otherwise the header is ignored and the socket peer is used, so a forged `X-Forwarded-For` can no longer choose the address that gets banned.
- Loopback, shared, private, link-local and unspecified addresses are never banned by `IPBlacklist` or `BotDefense`, and they resolve to `198.51.100.255`. IPv4 `0.0.0.0/8`, `10.0.0.0/8`, `100.64.0.0/10` (the RFC 6598 shared address space), `127.0.0.0/8`, `169.254.0.0/16`, `172.16.0.0/12` and `192.168.0.0/16`, and IPv6 `::`, `::1`, `fc00::/7` and `fe80::/10`, are covered (`ClientIpResolver.IsNonPublic`), and that one list is the only copy in the package: bot defense and the country block read it too.
- A forwarded or client IP header that claims such an address is ignored and logged as a possible spoofing probe (throttled, with the request path and the raw header), and the socket peer is used, including when a trusted proxy forwards the claim.
- Trusted proxies can also be registered the ASP.NET way, with `ForwardedHeadersOptions.KnownProxies` and `KnownIPNetworks` (`KnownNetworks` before .NET 10) in the request services; they are used only when `AddTrustedProxies` was not called, and the framework's built-in loopback defaults do not count, so a request from this machine cannot name its own identity.
- `IPBlacklist.ReplaceAll` drops entries for loopback, shared, private, link-local and unspecified addresses and for `198.51.100.255`, so loading a shared ban list can no longer spread a ban on localhost (the 2026-12-06 incident).
- Consumers behind an edge must call `AddClientIpHeader("X-Real-IP")` or `AddTrustedProxies(...)` (or already list the proxy in `ForwardedHeadersOptions.KnownProxies` / `KnownIPNetworks`), otherwise every client resolves to the socket peer.

## 4.0.0 (breaking)

Requires AnointedAutomation.Logging 3.0.0, whose `LogMessage` members are PascalCase. This package exposes `LogMessage` and `LogMessageEventArgs` in its public API (`IPBlacklistMiddleware.LogAdded` and `GetLogs()`), so handlers move to the new names: `e.log` is `e.Log`, and `.message`, `.messageSource`, `.localOperationName` and the other reference-type members are `Message`, `MessageSource`, `LocalOperationName` and so on. Middleware behaviour is unchanged.

## 3.1.0

- `BotDefenseOptions.TrustedCaller` (optional, code only): `Func<HttpContext, Task<string?>>` returning the id of a caller that authenticated successfully, or null. It runs before an existing ban is enforced and before a honeypot hit bans. A trusted caller is never banned: an existing ban is not enforced (Warning log with the caller id and IP), and a honeypot hit answers `404` with no ban and no zip bomb. A hook that throws is logged at Error and the caller is treated as untrusted (fail closed); a blank id is untrusted. The hook only runs on requests that would be blocked, banned or counted by the tracker, at most once per request (cached in `HttpContext.Items`); a cancelled request rethrows. With no hook set, behaviour is unchanged.
- `InvalidEndpointTrackerMiddleware` and `IPBlacklistMiddleware` use the same `BotDefenseOptions.TrustedCaller` hook (read from the request services through one shared resolver): a trusted caller's `404`, `401` and `403` responses are never counted toward a ban, and an existing `IPBlacklist` ban is not enforced for it (Warning log with the caller id and IP). A throwing hook fails closed. When `BotDefenseOptions` is not registered, nothing changes.

## 3.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

- `BanRecord.Ip` and `BanRecord.Reason` are now `required`: every `new BanRecord { ... }` must set both. `BanRecord.Path` and `BanRecord.UserAgent` are `string?`.
- `IBanStore.GetBanAsync` returns `Task<BanRecord?>` (null when the IP is not banned), and `IBanStore.BanAsync` takes `string? path, string? userAgent`. Implementers must change their signatures.
- `GoodCrawler.Name`, `GoodCrawler.UserAgentFragment` and `RouteRateLimit.PathPrefix` are now `required`.
- `ICountryLookup.Lookup` and `RirDelegatedCountryLookup.Lookup` return `string?` (null when the country is unknown). Implementers must change their signatures.
- `ICaptchaVerifier.VerifyAsync` takes `string? token, string? remoteIp`, and `CaptchaResult.Reason` is `string?`. `CaptchaOptions.SecretKey` and `VerifyUrl` are `string?`.
- `InvalidEndpointTrackerOptions.AuthCookieName`, `FormBotGuardOptions.SigningKey`, `BotDefenseOptions.UnbanRequestUrl` and `UnbanRequestPath`, `HoneypotPathOptions.FirstBanMessage` and `ClientIpOptions.ClientIpHeader` are `string?` (null means not set; `Validate()` still rejects a missing value where one is required).
- `BannedIP` members and constructor arguments are `string?` (a ban carries an IPv4 or an IPv6 address, not both), and `IPBlacklist.GetBlockReason` returns `string?`. `IPBlacklist.AddBannedIP`, `IsIPBlocked`, `Remove` and `RemoveBannedIP` accept a null or blank IP as before (ignored or not blocked).
- `IPBlacklist.IPBanned`, `IPBlacklist.IPUnbanned`, `IPBlacklistMiddleware.LogAdded` and `LogCleared` are nullable events.
- `ClientIpHeaderSetting.Current` and `ClientIpHeaderSetting.Effective` return `string?`. `ClientIpResolver.Resolve` returns `IPAddress?` (null when there is no socket peer), and its `trustedProxies` and `cloudflareRanges` arguments are `IpNetworkList?`. `ClientIpResolver.IsPeerTrusted` and `IsPeerCloudflare` take `IpNetworkList?` for the trusted proxies.
- `IpNetwork.TryParse`, `IpNetworkList.FindMatch`, `IpAllowlistState.FindAllowingRule` and `CountryDataState.Lookup` return `T?` with `[NotNullWhen(true)]` on the out parameter where it applies. Callers that declared the out variable non-nullable now get a warning; declare it `IpNetwork?`.
- `APIUtility.GetClientPublicIPAddress` overloads take `string? clientIpHeader` (null uses the process-wide header, or X-Forwarded-For).
- Arguments that were never valid now throw `ArgumentNullException` up front instead of a `NullReferenceException` later: the `RequestDelegate` of every middleware, the services, options and configuration of the `Add*` and `Use*` extensions, the `HttpClient`, state and options of the allowlist and country refreshers, the clock and resolver delegates, `IPBlacklistMiddleware.AddLog`, `ClientIpResolver.Resolve` and `ApiKeyAuthMiddleware` (`headerName` and `protectedPathPrefix`).
- `FormBotGuard.CreateTimingToken` and `Check` throw `InvalidOperationException` with a clear message when no `SigningKey` is configured (they threw `ArgumentNullException` from the HMAC before).
- `IpProviderListParser.Parse` throws `FormatException` for a JSON provider list with a null range entry (it added a null before and failed later).

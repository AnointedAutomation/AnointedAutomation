# Changelog: AnointedAutomation.APIMiddlewares

## 4.1.0

Additive: Web Bot Auth verification for signed agent requests (IETF Web Bot Auth HTTP Message Signatures draft).

- `WebBotAuthVerifier` verifies a request against the agent's published key directory. The signature must cover both `@authority` and `@target-uri`, carry `tag="web-bot-auth"` and a `created` parameter; `expires` is honoured and the age is capped by `WebBotAuthOptions.MaxSignatureAge`. An optional `WebBotAuthNonceGuard` rejects a replayed signature. Outcomes are typed (`Verified`, `InvalidSignature`, `Malformed`, `Unsigned`, `DirectoryUnavailable`, `UnsupportedAlgorithm`).
- `BclWebBotAuthSignatureVerifier` covers ECDSA P-256/P-384/P-521 and RSA PKCS#1 v1.5/PSS through the base class library. Ed25519/EdDSA is reported as unsupported because .NET has no public Ed25519 implementation; register an `IWebBotAuthSignatureVerifier` for it.
- `WebBotAuthKeyDirectoryClient` fetches and caches `/.well-known/http-message-signatures-directory`, and `WebBotAuthCrawlerVerifier` plugs the verifier into the existing `ICrawlerVerifier` path. A claimed good crawler passes only when the verified agent origin is listed in `GoodCrawler.SignatureAgentOrigins`; an empty list passes no origin (fail closed), because a web bot signature proves the agent origin, not the User-Agent.
- Key-directory fetches are guarded. `WebBotAuthOptions.AllowPrivateHosts` (off by default) and `ResolveHost` control the guard, and `HttpWebBotAuthKeyDirectoryClient.CreateHttpClient` builds the guarded client. It resolves and validates the host before connecting, refuses private or unresolvable hosts and redirects, caps the body at `MaxKeyDirectoryBytes`, caches failures briefly, and records why in `LastFailure`.
- `WebBotAuthServiceCollectionExtensions.AddWebBotAuth` registers the directory client, nonce guard and verifier.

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

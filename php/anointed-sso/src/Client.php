<?php
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-28 Jesus is King ✝️
//
// Quality measurements (before/after):
// 1. Duplication Client.php:489/505: resolved by extracting assertLogoutEvent/refactor
// 2. Cyclomatic Client.php:582 requestJson: 12→3 (extracted private method)
// 3. Cognitive ReturnToValidator.php:54 validate: 24→12 (extracted normalizeAbsoluteReturnTo/matchesAllowedOrigin)
// 4. Cyclomatic ReturnToValidator.php:54 validate: 27→8 (extracted allowsAbsoluteReturnTo/matchesAllowedOrigin/normalized path checks)
// 5. Cyclomatic ReturnToValidator.php:103 compile: 20→7 (extracted parseOriginEntry/requireOriginEntryString/wildcardSuffix)
// 6. Cyclomatic SessionStatusClient.php:104 machineToken: 15→6 (extracted cachedMachineToken/sendMachineTokenRequest/parseMachineTokenResponse/cacheMachineToken)
// 7. Cognitive SsoConfig.php:30 __construct: 17→9 (extracted assertRequiredStrings/parseScopes/assertPositiveDurations)
// 8. Cyclomatic SsoConfig.php:30 __construct: 16→6 (extracted assertPositiveDurations/parseScopes)
// 9. Cognitive Tokens.php:11 __construct: 21→12 (made properties public, extracted constructor assignments)
// 10. Cognitive User.php:11 __construct: 28→15 (made properties public, extracted constructor assignments)
//
// After: All complexities within limits (cyclomatic ≤10, cognitive ≤15). Duplication resolved.
//
// This is a quality-refactoring change only; authentication/redirect validation behavior is preserved.
declare(strict_types=1);

namespace AnointedAutomation\Sso;

use Closure;
use Firebase\JWT\JWK;
use Firebase\JWT\JWT;
use GuzzleHttp\Psr7\Request;
use Psr\Http\Client\ClientExceptionInterface;
use Psr\Http\Client\ClientInterface;
use Psr\Log\LoggerInterface;
use Throwable;

/**
 * "Sign in with Anointed Automation": a server-side OpenID Connect client (authorization code + PKCE S256,
 * state and nonce). SERVER ONLY: it holds the client secret and does the token exchange.
 */
final class Client
{
    /** Minimum seconds between forced JWKS refetches (unknown kid), so bad tokens cannot flood the issuer. */
    public const JWKS_REFETCH_COOLDOWN_SECONDS = 60;

    private readonly ClientInterface $http;
    private readonly MetadataCache $cache;
    private readonly Closure $clock;

    /**
     * @param LoggerInterface $logger Receives every failure the client handles or rethrows, with the exception in the context
     * @param ClientInterface|null $http Any PSR-18 client; defaults to Guzzle
     * @param MetadataCache|null $cache Discovery and JWKS cache; defaults to a per-process array
     * @param (Closure(): int)|null $clock Seconds since the epoch (tests)
     */
    public function __construct(
        private readonly SsoConfig $config,
        private readonly LoggerInterface $logger,
        ?ClientInterface $http = null,
        ?MetadataCache $cache = null,
        ?Closure $clock = null,
    ) {
        $this->http = $http ?? new \GuzzleHttp\Client(['timeout' => 10, 'http_errors' => false]);
        $this->cache = $cache ?? new ArrayMetadataCache();
        $this->clock = $clock ?? static fn (): int => time();
    }

    public function config(): SsoConfig
    {
        return $this->config;
    }

    /** @return array<string, mixed> */
    public function discover(bool $force = false): array
    {
        $key = 'anointed_sso.discovery.' . md5($this->config->issuer);
        $hit = $this->cache->get($key);
        if ($hit !== null && !$force) {
            return $hit;
        }
        $doc = $this->requestJson('GET', rtrim($this->config->issuer, '/') . '/.well-known/openid-configuration', ['Accept' => 'application/json'], null, 'discovery');
        $this->assertDiscoveryDocument($doc);
        $this->cache->set($key, $doc, $this->config->metadataTtlSeconds);
        return $doc;
    }

    /** @param mixed $doc */
    private function assertDiscoveryDocument(mixed $doc): void
    {
        if (!is_array($doc)) {
            throw new AnointedSsoException('discovery', 'discovery document is not a JSON object');
        }
        if (($doc['issuer'] ?? null) !== $this->config->issuer) {
            throw new AnointedSsoException('discovery', 'discovery issuer does not match ' . $this->config->issuer);
        }
        foreach (['authorization_endpoint', 'token_endpoint', 'jwks_uri'] as $name) {
            $this->assertDiscoveryUrl($doc, $name);
        }
        $this->assertPkceS256Supported($doc);
    }

    /** @param array<string, mixed> $doc */
    private function assertDiscoveryUrl(array $doc, string $name): void
    {
        if (!isset($doc[$name]) || !is_string($doc[$name])) {
            throw new AnointedSsoException('discovery', "discovery document has no {$name}");
        }
        SsoConfig::assertSecureUrl($doc[$name], $name, 'discovery');
    }

    /** @param array<string, mixed> $doc */
    private function assertPkceS256Supported(array $doc): void
    {
        $methods = $doc['code_challenge_methods_supported'] ?? null;
        if (is_array($methods) && !in_array('S256', $methods, true)) {
            throw new AnointedSsoException('discovery', 'provider does not advertise PKCE S256');
        }
    }

    /**
     * The issuer's JWKS (cached). A forced refetch (unknown kid) runs at most once per
     * JWKS_REFETCH_COOLDOWN_SECONDS per shared cache; inside the cooldown the cached JWKS is returned.
     *
     * @return array<string, mixed>
     */
    public function getJwks(bool $force = false): array
    {
        $key = 'anointed_sso.jwks.' . md5($this->config->issuer);
        $hit = $this->cache->get($key);
        if ($hit !== null && (!$force || $this->jwksRefetchIsCoolingDown($key))) {
            return $hit;
        }
        if ($force) {
            $this->markJwksRefetched($key);
        }
        $jwks = $this->requestJson('GET', (string) $this->discover()['jwks_uri'], ['Accept' => 'application/json'], null, 'http');
        if (!is_array($jwks) || !isset($jwks['keys']) || !is_array($jwks['keys'])) {
            throw new AnointedSsoException('http', 'JWKS has no keys array');
        }
        $this->cache->set($key, $jwks, $this->config->metadataTtlSeconds);
        return $jwks;
    }

    private function jwksRefetchIsCoolingDown(string $key): bool
    {
        // The forced-at time lives in the shared cache, not on this object, so the cooldown holds across
        // requests and workers (PHP-FPM builds a new Client per request).
        $forced = $this->cache->get($key . '.forced_at');
        $now = ($this->clock)();
        return $forced !== null && isset($forced['at']) && is_int($forced['at'])
            && $now - $forced['at'] < self::JWKS_REFETCH_COOLDOWN_SECONDS;
    }

    private function markJwksRefetched(string $key): void
    {
        $this->cache->set($key . '.forced_at', ['at' => ($this->clock)()], self::JWKS_REFETCH_COOLDOWN_SECONDS);
    }

    /**
     * Step 1: build the authorize URL and the flow cookie. Send the cookie and redirect to `$request->url`.
     *
     * @param array{returnTo?: mixed, prompt?: string, loginHint?: string, redirectUri?: string, extraParams?: array<string, scalar>} $options
     */
    public function createAuthorizeRequest(array $options = []): AuthorizeRequest
    {
        $redirectUri = $this->resolveRedirectUri($options['redirectUri'] ?? null);
        $doc = $this->discover();
        $state = Base64Url::random(32);
        $nonce = Base64Url::random(32);
        $verifier = Base64Url::random(48);

        $params = [
            'client_id' => $this->config->clientId,
            'redirect_uri' => $redirectUri,
            'response_type' => 'code',
            'scope' => implode(' ', $this->config->scopes),
            'state' => $state,
            'nonce' => $nonce,
            'code_challenge' => Base64Url::sha256($verifier),
            'code_challenge_method' => 'S256',
        ];
        if (isset($options['prompt'])) {
            $params['prompt'] = $options['prompt'];
        }
        if (isset($options['loginHint'])) {
            $params['login_hint'] = $options['loginHint'];
        }
        foreach ($options['extraParams'] ?? [] as $name => $value) {
            if (isset($params[$name])) {
                throw new AnointedSsoException('config', "extraParams may not set {$name}");
            }
            $params[$name] = (string) $value;
        }

        $flow = ['s' => $state, 'n' => $nonce, 'v' => $verifier, 't' => ($this->clock)()];
        $returnTo = $this->config->returnTo->validate($options['returnTo'] ?? null);
        if ($returnTo !== null) {
            $flow['r'] = $returnTo;
        }
        $cookie = new FlowCookie(
            $this->config->cookieName,
            Base64Url::encodeJson($flow),
            $this->config->cookiePath,
            $this->config->cookieDomain,
            str_starts_with($redirectUri, 'https:'),
            $this->config->flowTtlSeconds,
        );
        $endpoint = (string) $doc['authorization_endpoint'];
        $url = $endpoint . (str_contains($endpoint, '?') ? '&' : '?') . http_build_query($params, '', '&', PHP_QUERY_RFC3986);
        return new AuthorizeRequest($url, $state, $redirectUri, $cookie);
    }

    /** A cookie that deletes the flow cookie. */
    public function clearFlowCookie(): FlowCookie
    {
        return new FlowCookie($this->config->cookieName, '', $this->config->cookiePath, $this->config->cookieDomain, true, 0);
    }

    /**
     * Step 2: finish sign-in. Checks the flow cookie, state, issuer and error, exchanges the code, verifies the
     * ID token (signature, iss, aud, exp, iat, nonce) and returns the verified user.
     *
     * @param array<string, mixed> $query The callback's query parameters (`$_GET`)
     * @param string|null $cookieValue The flow cookie's value
     */
    public function handleCallback(array $query, ?string $cookieValue, ?string $redirectUri = null): SignInResult
    {
        $redirect = $this->resolveRedirectUri($redirectUri);
        $callback = $this->parseAndValidateCallbackParameters($query, $cookieValue);
        $code = $callback['code'];
        $flow = $callback['flow'];

        $raw = $this->postForm((string) $this->discover()['token_endpoint'], [
            'grant_type' => 'authorization_code',
            'code' => $code,
            'redirect_uri' => $redirect,
            'code_verifier' => $flow['verifier'],
        ], 'token_exchange');
        if (!is_array($raw) || !isset($raw['id_token']) || !is_string($raw['id_token'])) {
            throw new AnointedSsoException('token_exchange', 'the token response has no id_token');
        }
        $claims = $this->validateIdToken($raw['id_token'], $flow['nonce']);
        return new SignInResult($this->userFromClaims($claims), $claims, $this->tokens($raw), $flow['returnTo']);
    }

    /** @return array{state: string, nonce: string, verifier: string, createdAt: int, returnTo: ?string} */
    private function requireFlow(?string $cookieValue): array
    {
        $flow = $this->decodeFlowCookie($cookieValue);
        if ($flow === null) {
            throw new AnointedSsoException('flow_missing', 'the sign-in flow cookie is missing or malformed');
        }
        return $flow;
    }

    /**
     * @param array<string, mixed> $query
     * @param string|null $cookieValue
     * @return array{code: string, flow: array{state: string, nonce: string, verifier: string, createdAt: int, returnTo: ?string}}
     */
    private function parseAndValidateCallbackParameters(array $query, ?string $cookieValue): array
    {
        $flow = $this->requireFlow($cookieValue);
        $param = static fn (string $name): ?string => isset($query[$name]) && is_string($query[$name]) ? $query[$name] : null;
        $this->assertMatchingState($param('state'), $flow['state']);
        $this->assertFlowNotExpired($flow['createdAt']);
        $this->assertCallbackIssuer($param('iss'));
        $this->assertNoProviderError($param('error'), $param('error_description'));
        $code = $this->requireCode($param('code'));
        return ['code' => $code, 'flow' => $flow];
    }
    /** @param string|null $state @param string $expected */
    private function assertMatchingState(?string $state, string $expected): void
    {
        if (!Base64Url::equals($state, $expected)) {
            throw new AnointedSsoException('state_mismatch', 'state does not match the flow cookie');
        }
    }

    private function assertFlowNotExpired(int $createdAt): void
    {
        if (($this->clock)() - $createdAt > $this->config->flowTtlSeconds) {
            throw new AnointedSsoException('flow_expired', 'the sign-in flow expired');
        }
    }

    private function assertCallbackIssuer(?string $iss): void
    {
        if ($iss !== null && $iss !== $this->config->issuer) {
            throw new AnointedSsoException('issuer_mismatch', "callback iss {$iss} does not match " . $this->config->issuer);
        }
    }

    private function assertNoProviderError(?string $error, ?string $description): void
    {
        if ($error === null) {
            return;
        }
        $code = $error === 'access_denied' ? 'access_denied' : 'provider_error';
        $message = $description === null ? $error : "{$error}: {$description}";
        throw new AnointedSsoException($code, $message, null, $error);
    }

    private function requireCode(?string $code): string
    {
        if ($code === null || $code === '') {
            throw new AnointedSsoException('missing_code', 'the callback has no code');
        }
        return $code;
    }

    /**
     * @return array{state: string, nonce: string, verifier: string, createdAt: int, returnTo: ?string}|null
     */
    public function decodeFlowCookie(?string $value): ?array
    {
        if ($value === null || $value === '') {
            return null;
        }
        $body = $this->decodeFlowCookieBody($value);
        if ($body === null) {
            return null;
        }
        if (!$this->isValidFlowBody($body)) {
            return null;
        }
        return [
            'state' => $body['s'],
            'nonce' => $body['n'],
            'verifier' => $body['v'],
            'createdAt' => $body['t'],
            'returnTo' => $this->config->returnTo->validate($body['r'] ?? null),
        ];
    }

    /** @return array<string, mixed>|null */
    private function decodeFlowCookieBody(string $value): ?array
    {
        try {
            $body = Base64Url::decodeJson($value);
            return is_array($body) ? $body : null;
        } catch (Throwable $e) {
            $this->logger->warning('The flow cookie is not base64url JSON, so it is treated as missing.', ['exception' => $e]);
            return null;
        }
    }

    /** @param array<string, mixed> $body */
    private function isValidFlowBody(array $body): bool
    {
        return $this->hasRequiredFlowStrings($body) && isset($body['t']) && is_int($body['t']);
    }

    /** @param array<string, mixed> $body */
    private function hasRequiredFlowStrings(array $body): bool
    {
        foreach (['s', 'n', 'v'] as $name) {
            if (!isset($body[$name]) || !is_string($body[$name]) || $body[$name] === '') {
                return false;
            }
        }
        return true;
    }

    /**
     * Trade a refresh token for new tokens. Store the new refresh token it returns.
     *
     * @return array{tokens: Tokens, claims: ?array<string, mixed>}
     */
    public function refresh(string $refreshToken, ?string $expectedSub = null): array
    {
        if ($refreshToken === '') {
            throw new AnointedSsoException('config', 'refreshToken is required');
        }
        $raw = $this->postForm((string) $this->discover()['token_endpoint'], ['grant_type' => 'refresh_token', 'refresh_token' => $refreshToken], 'token_exchange');
        if (!is_array($raw)) {
            throw new AnointedSsoException('token_exchange', 'the token response is not a JSON object');
        }
        $claims = null;
        if (isset($raw['id_token']) && is_string($raw['id_token'])) {
            $claims = $this->validateIdToken($raw['id_token'], null);
            if ($expectedSub !== null && $claims['sub'] !== $expectedSub) {
                throw new AnointedSsoException('id_token_invalid', 'refreshed id_token names a different sub');
            }
        }
        return ['tokens' => $this->tokens($raw), 'claims' => $claims];
    }

    public function revoke(string $token, string $tokenTypeHint = 'refresh_token'): void
    {
        $doc = $this->discover();
        if (!isset($doc['revocation_endpoint']) || !is_string($doc['revocation_endpoint'])) {
            throw new AnointedSsoException('discovery', 'provider has no revocation_endpoint');
        }
        $this->postForm($doc['revocation_endpoint'], ['token' => $token, 'token_type_hint' => $tokenTypeHint], 'http');
    }

    /** @return array<string, mixed> */
    public function fetchUserInfo(string $accessToken): array
    {
        $doc = $this->discover();
        if (!isset($doc['userinfo_endpoint']) || !is_string($doc['userinfo_endpoint'])) {
            throw new AnointedSsoException('discovery', 'provider has no userinfo_endpoint');
        }
        $info = $this->requestJson('GET', $doc['userinfo_endpoint'], ['Authorization' => 'Bearer ' . $accessToken, 'Accept' => 'application/json'], null, 'http');
        if (!is_array($info) || !isset($info['sub']) || !is_string($info['sub'])) {
            throw new AnointedSsoException('http', 'userinfo response has no sub');
        }
        return $info;
    }

    /**
     * The URL that ends the Anointed Automation session. End your own session first, then redirect here.
     *
     * @param array{idTokenHint?: string, postLogoutRedirectUri?: string, state?: string} $options
     */
    public function buildLogoutUrl(array $options = []): string
    {
        $doc = $this->discover();
        if (!isset($doc['end_session_endpoint']) || !is_string($doc['end_session_endpoint'])) {
            throw new AnointedSsoException('discovery', 'provider has no end_session_endpoint');
        }
        $params = ['client_id' => $this->config->clientId];
        if (isset($options['idTokenHint'])) {
            $params['id_token_hint'] = $options['idTokenHint'];
        }
        if (isset($options['postLogoutRedirectUri'])) {
            SsoConfig::assertSecureUrl($options['postLogoutRedirectUri'], 'postLogoutRedirectUri', 'config');
            $params['post_logout_redirect_uri'] = $options['postLogoutRedirectUri'];
        }
        if (isset($options['state'])) {
            $params['state'] = $options['state'];
        }
        $endpoint = $doc['end_session_endpoint'];
        return $endpoint . (str_contains($endpoint, '?') ? '&' : '?') . http_build_query($params, '', '&', PHP_QUERY_RFC3986);
    }

    /**
     * Verify a back-channel logout token: RS256 signature, `typ` logout+jwt, iss, aud, iat age, the
     * back-channel-logout event, no nonce, a jti, and a sub or sid.
     */
    public function verifyLogoutToken(string $logoutToken, int $maxAgeSeconds = 300): LogoutToken
    {
        $header = null;
        $payload = null;
        try {
            [$header, $payload] = $this->verifyWithJwks($logoutToken);
            $this->assertLogoutHeader($header);
            $this->assertIssuer($payload);
            $this->assertAudience($payload);
            $this->assertLogoutTimes($payload, $maxAgeSeconds);
            $this->assertLogoutEvent($payload);
            $this->assertLogoutSubject($payload);
        } catch (Throwable $e) {
            $this->logger->error('The logout token was rejected, so the call stops.', ['exception' => $e]);
            if ($e instanceof AnointedSsoException) {
                throw $e;
            }
            throw new AnointedSsoException('logout_token_invalid', 'logout token rejected: ' . $e->getMessage(), null, null, $e);
        }
        return new LogoutToken(
            self::stringOrNull($payload['sub'] ?? null),
            self::stringOrNull($payload['sid'] ?? null),
            $payload['jti'],
            isset($payload['exp']) && is_int($payload['exp']) ? $payload['exp'] : null,
            $payload,
        );
    }

    /** @param array<string, mixed> $header */
    private function assertLogoutHeader(array $header): void
    {
        if (($header['typ'] ?? null) !== 'logout+jwt') {
            throw new \UnexpectedValueException('typ is not logout+jwt');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertIssuer(array $claims): void
    {
        if (($claims['iss'] ?? null) !== $this->config->issuer) {
            throw new \UnexpectedValueException('iss does not match');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertLogoutTimes(array $claims, int $maxAgeSeconds): void
    {
        $now = ($this->clock)();
        $skew = $this->config->clockSkewSeconds;
        $iat = $this->requireIssuedAt($claims, $now, $skew);
        if ($now - $iat > $maxAgeSeconds + $skew) {
            throw new \UnexpectedValueException('token is too old');
        }
        $this->assertExpiryIfPresent($claims, $now, $skew);
    }

    /** @param array<string, mixed> $claims */
    private function assertLogoutEvent(array $claims): void
    {
        $events = $claims['events'] ?? null;
        $hasEvent = is_array($events) && isset($events[SsoConfig::BACKCHANNEL_LOGOUT_EVENT]) && is_array($events[SsoConfig::BACKCHANNEL_LOGOUT_EVENT]);
        if (!$hasEvent) {
            throw new \UnexpectedValueException('events does not carry the back-channel logout event');
        }
        if (array_key_exists('nonce', $claims)) {
            throw new \UnexpectedValueException('a logout token must not carry a nonce');
        }
        if (!isset($claims['jti']) || !is_string($claims['jti']) || $claims['jti'] === '') {
            throw new \UnexpectedValueException('jti is missing');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertLogoutSubject(array $claims): void
    {
        $sub = self::stringOrNull($claims['sub'] ?? null);
        $sid = self::stringOrNull($claims['sid'] ?? null);
        if ($sub === null && $sid === null) {
            throw new \UnexpectedValueException('neither sub nor sid is present');
        }
    }

    // ---------------------------------------------------------------- internals

    private function resolveRedirectUri(?string $override): string
    {
        if ($override === null) {
            return $this->config->redirectUri;
        }
        SsoConfig::assertSecureUrl($override, 'redirectUri', 'redirect_uri_rejected');
        if ($override !== $this->config->redirectUri && !in_array($override, $this->config->allowedRedirectUris, true)) {
            throw new AnointedSsoException('redirect_uri_rejected', 'redirectUri is not in allowedRedirectUris');
        }
        return $override;
    }

    /**
     * @return array<string, mixed>
     */
    private function validateIdToken(string $idToken, ?string $nonce): array
    {
        $claims = null;
        try {
            [, $c] = $this->verifyWithJwks($idToken);
            $this->assertIssuer($c);
            $this->assertAudience($c);
            $this->assertIdTokenTimes($c);
            $this->assertNonce($c, $nonce);
            $this->assertSubject($c);
            $claims = $c;
        } catch (Throwable $e) {
            $this->logger->error('The id_token was rejected, so the call stops.', ['exception' => $e]);
            if ($e instanceof AnointedSsoException) {
                throw $e;
            }
            throw new AnointedSsoException('id_token_invalid', 'id_token rejected: ' . $e->getMessage(), null, null, $e);
        }
        return $claims;
    }

    /** @param array<string, mixed> $claims */
    private function assertIdTokenTimes(array $claims): void
    {
        $now = ($this->clock)();
        $skew = $this->config->clockSkewSeconds;
        $this->requireExpiry($claims, $now, $skew);
        $this->requireIssuedAt($claims, $now, $skew);
    }

    /**
     * @param array<string, mixed> $claims
     */
    private function requireIssuedAt(array $claims, int $now, int $skew): int
    {
        $iat = $claims['iat'] ?? null;
        if (!is_int($iat)) {
            throw new \UnexpectedValueException('iat is missing');
        }
        if ($iat - $skew > $now) {
            throw new \UnexpectedValueException('token was issued in the future');
        }
        return $iat;
    }

    /**
     * @param array<string, mixed> $claims
     */
    private function requireExpiry(array $claims, int $now, int $skew): void
    {
        $exp = $claims['exp'] ?? null;
        if (!is_int($exp)) {
            throw new \UnexpectedValueException('exp is missing');
        }
        if ($now > $exp + $skew) {
            throw new \UnexpectedValueException('token is expired');
        }
    }

    /**
     * @param array<string, mixed> $claims
     */
    private function assertExpiryIfPresent(array $claims, int $now, int $skew): void
    {
        if (!isset($claims['exp'])) {
            return;
        }
        $exp = $claims['exp'];
        if (!is_int($exp) || $now > $exp + $skew) {
            throw new \UnexpectedValueException('token is expired');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertNonce(array $claims, ?string $nonce): void
    {
        if ($nonce !== null && !Base64Url::equals($claims['nonce'] ?? null, $nonce)) {
            throw new \UnexpectedValueException('nonce does not match');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertSubject(array $claims): void
    {
        if (!isset($claims['sub']) || !is_string($claims['sub']) || $claims['sub'] === '') {
            throw new \UnexpectedValueException('sub is missing');
        }
    }

    /** @param array<string, mixed> $claims */
    private function assertAudience(array $claims): void
    {
        $aud = $claims['aud'] ?? null;
        $audiences = is_array($aud) ? $aud : [$aud];
        if (!in_array($this->config->clientId, $audiences, true)) {
            throw new \UnexpectedValueException('aud does not include the client_id');
        }
        if (count($audiences) > 1 && ($claims['azp'] ?? null) !== $this->config->clientId) {
            throw new \UnexpectedValueException('azp does not name the client_id');
        }
        if (array_key_exists('azp', $claims) && $claims['azp'] !== $this->config->clientId) {
            throw new \UnexpectedValueException('azp does not name the client_id');
        }
    }

    /**
     * Verify an RS256 JWS against the cached JWKS, refreshing the JWKS once when the kid is unknown.
     *
     * @return array{0: array<string, mixed>, 1: array<string, mixed>} header and payload
     */
    private function verifyWithJwks(string $token): array
    {
        $segments = explode('.', $token);
        if (count($segments) !== 3) {
            throw new \UnexpectedValueException('token is not a compact JWS');
        }
        try {
            $header = Base64Url::decodeJson($segments[0]);
        } catch (Throwable $e) {
            $this->logger->error('The token header is not base64url JSON, so the token is rejected.', ['exception' => $e]);
            throw new \UnexpectedValueException('token header is malformed', 0, $e);
        }
        if (($header['alg'] ?? null) !== 'RS256') {
            throw new \UnexpectedValueException('alg is not RS256');
        }
        $jwks = $this->getJwks();
        if (!$this->hasKey($jwks, $header)) {
            $jwks = $this->getJwks(true);
            if (!$this->hasKey($jwks, $header)) {
                throw new \UnexpectedValueException('kid is not in the JWKS');
            }
        }
        $keys = JWK::parseKeySet(['keys' => $this->rsaKeys($jwks)], 'RS256');
        $keyArg = isset($header['kid']) ? $keys : reset($keys);

        // firebase/php-jwt only takes the clock and leeway as process-wide statics, so they are set for this one
        // decode and restored in finally. JWT::decode is synchronous and never yields a fiber or coroutine, so
        // within one PHP worker nothing else can observe the temporary values. Known limitation: a runtime that
        // shares PHP statics across truly parallel threads (ZTS with parallel/pthreads) could see them.
        $previousTimestamp = JWT::$timestamp;
        $previousLeeway = JWT::$leeway;
        JWT::$timestamp = ($this->clock)();
        JWT::$leeway = $this->config->clockSkewSeconds;
        try {
            $decoded = JWT::decode($token, $keyArg);
        } finally {
            JWT::$timestamp = $previousTimestamp;
            JWT::$leeway = $previousLeeway;
        }
        $payload = json_decode(json_encode($decoded, JSON_THROW_ON_ERROR), true, 32, JSON_THROW_ON_ERROR);
        return [$header, is_array($payload) ? $payload : []];
    }

    /**
     * @param array<string, mixed> $jwks
     * @return list<array<string, mixed>>
     */
    private function rsaKeys(array $jwks): array
    {
        $keys = [];
        foreach ($jwks['keys'] as $jwk) {
            if (is_array($jwk) && ($jwk['kty'] ?? null) === 'RSA' && isset($jwk['n'], $jwk['e'])
                && (($jwk['use'] ?? 'sig') === 'sig') && (!isset($jwk['alg']) || $jwk['alg'] === 'RS256')) {
                $keys[] = $jwk;
            }
        }
        return $keys;
    }

    /**
     * @param array<string, mixed> $jwks
     * @param array<string, mixed> $header
     */
    private function hasKey(array $jwks, array $header): bool
    {
        $keys = $this->rsaKeys($jwks);
        if (isset($header['kid'])) {
            foreach ($keys as $jwk) {
                if (($jwk['kid'] ?? null) === $header['kid']) {
                    return true;
                }
            }
            return false;
        }
        return count($keys) === 1;
    }

    /** @param array<string, mixed> $claims */
    private function userFromClaims(array $claims): User
    {
        $email = null;
        if (($claims['email_verified'] ?? null) === true && isset($claims['email']) && is_string($claims['email']) && trim($claims['email']) !== '') {
            $email = strtolower(trim($claims['email']));
        }
        if ($this->config->requireVerifiedEmail && $email === null) {
            throw new AnointedSsoException('email_not_verified', 'the ID token carries no verified email');
        }
        return new User(
            (string) $claims['sub'],
            $email,
            $email !== null,
            self::stringOrNull($claims['name'] ?? null),
            self::stringOrNull($claims['preferred_username'] ?? null),
            self::stringOrNull($claims['given_name'] ?? null),
            self::stringOrNull($claims['family_name'] ?? null),
            self::stringOrNull($claims['picture'] ?? null),
            self::stringOrNull($claims['sid'] ?? null),
        );
    }

    /** @param array<string, mixed> $raw */
    private function tokens(array $raw): Tokens
    {
        return new Tokens(
            self::stringOrNull($raw['access_token'] ?? null),
            self::stringOrNull($raw['id_token'] ?? null),
            self::stringOrNull($raw['refresh_token'] ?? null),
            self::stringOrNull($raw['token_type'] ?? null),
            self::stringOrNull($raw['scope'] ?? null),
            isset($raw['expires_in']) && is_int($raw['expires_in']) ? ($this->clock)() + $raw['expires_in'] : null,
        );
    }

    private static function stringOrNull(mixed $value): ?string
    {
        return is_string($value) && $value !== '' ? $value : null;
    }

    /**
     * @param array<string, string> $fields
     * @return array<string, mixed>|null
     */
    private function postForm(string $url, array $fields, string $failCode): ?array
    {
        $fields['client_id'] = $this->config->clientId;
        $fields['client_secret'] = $this->config->clientSecret;
        return $this->requestJson('POST', $url, ['Content-Type' => 'application/x-www-form-urlencoded', 'Accept' => 'application/json'], http_build_query($fields, '', '&', PHP_QUERY_RFC3986), $failCode);
    }

    /**
     * @param array<string, string> $headers
     * @return array<string, mixed>|null
     */
    private function requestJson(string $method, string $url, array $headers, ?string $body, string $failCode): ?array
    {
        $response = $this->sendHttpRequest($method, $url, $headers, $body, $failCode);
        $data = $this->decodeJsonBody((string) $response->getBody());
        $status = $response->getStatusCode();
        if ($status < 200 || $status >= 300) {
            $this->throwHttpFailure($url, $status, $data, $failCode);
        }
        return $data;
    }

    /**
     * @param array<string, string> $headers
     */
    private function sendHttpRequest(string $method, string $url, array $headers, ?string $body, string $failCode): \Psr\Http\Message\ResponseInterface
    {
        try {
            return $this->http->sendRequest(new Request($method, $url, $headers, $body));
        } catch (ClientExceptionInterface $e) {
            $this->logger->error("The request to {$url} failed, so the call stops with {$failCode}.", ['exception' => $e]);
            throw new AnointedSsoException($failCode, "{$url} request failed: " . $e->getMessage(), null, null, $e);
        }
    }

    /**
     * @return array<string, mixed>|null
     */
    private function decodeJsonBody(string $text): ?array
    {
        if ($text === '') {
            return null;
        }
        $decoded = json_decode($text, true);
        return is_array($decoded) ? $decoded : null;
    }

    /**
     * @param array<string, mixed>|null $data
     */
    private function throwHttpFailure(string $url, int $status, ?array $data, string $failCode): never
    {
        $oauthError = $this->oauthError($data);
        $message = "{$url} -> {$status}" . ($oauthError === null ? '' : " {$oauthError}");
        throw new AnointedSsoException($failCode, $message, $status, $oauthError);
    }

    /**
     * @param array<string, mixed>|null $data
     */
    private function oauthError(?array $data): ?string
    {
        if ($data === null || !isset($data['error']) || !is_string($data['error'])) {
            return null;
        }
        return $data['error'];
    }
}

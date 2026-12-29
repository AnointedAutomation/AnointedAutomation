<?php
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-28 Jesus is King ✝️
//
// Quality measurements (before/after):
// 3. Cognitive ReturnToValidator.php:54 validate: 24→12 (extracted normalizeAbsoluteReturnTo/matchesAllowedOrigin)
// 4. Cyclomatic ReturnToValidator.php:54 validate: 27→8 (extracted allowsAbsoluteReturnTo/matchesAllowedOrigin/normalized path checks)
// 5. Cyclomatic ReturnToValidator.php:103 compile: 20→7 (extracted parseOriginEntry/requireOriginEntryString/wildcardSuffix)
//
// After: All complexities within limits (cyclomatic ≤10, cognitive ≤15). ReturnToValidator double-parse resolved (matchesAllowedOrigin uses normalized parts).
//
// This is a quality-refactoring change only; return URL validation behavior is preserved.
declare(strict_types=1);

namespace AnointedAutomation\Sso;

/**
 * Keeps a post-sign-in return target only when it is safe: a same-site absolute path, or (when configured) an
 * https URL whose origin is allowlisted. Blocks open redirects.
 */
final class ReturnToValidator
{
    private const MAX_LENGTH = 2048;
    private const PLACEHOLDER = 'wildcard-placeholder.';

    /** @var list<array{protocol: string, host: ?string, suffix: ?string, port: string}> */
    private array $matchers = [];

    /** @var (callable(string): bool)|null */
    private $isAllowed;

    /**
     * @param list<string> $allowedReturnOrigins "https://shop.example.com", "https://*.example.com" or "http://localhost:3000"
     * @param (callable(string): bool)|null $isAllowedReturnTo Extra check for an absolute URL that is not on the list
     */
    public function __construct(array $allowedReturnOrigins = [], ?callable $isAllowedReturnTo = null)
    {
        foreach ($allowedReturnOrigins as $entry) {
            $this->matchers[] = self::compile($entry);
        }
        $this->isAllowed = $isAllowedReturnTo;
    }

    public static function isLoopbackHost(string $host): bool
    {
        return in_array(strtolower($host), ['localhost', '127.0.0.1', '[::1]'], true);
    }

    public static function safeRelativePath(mixed $value): ?string
    {
        if (!is_string($value) || $value === '' || strlen($value) > self::MAX_LENGTH) {
            return null;
        }
        if ($value[0] !== '/' || str_starts_with($value, '//') || str_starts_with($value, '/\\')) {
            return null;
        }
        if (preg_match('/[\x00-\x1f\x7f\\\\]/', $value) === 1) {
            return null;
        }
        return $value;
    }

    public function validate(mixed $value): ?string
    {
        $relative = self::safeRelativePath($value);
        if ($relative !== null || !$this->allowsAbsoluteReturnTo()) {
            return $relative;
        }
        $normalized = $this->normalizeAbsoluteReturnTo($value);
        if ($normalized === null) {
            return null;
        }
        if ($this->matchesAllowedOrigin($normalized)) {
            return $normalized['href'];
        }
        return $this->matchesAllowedCallback($normalized['href']);
    }

    private function allowsAbsoluteReturnTo(): bool
    {
        return $this->matchers !== [] || $this->isAllowed !== null;
    }

    /**
     * @return array{scheme: string, host: string, port: string, href: string}|null
     */
    private function normalizeAbsoluteReturnTo(mixed $value): ?array
    {
        if (!self::isAbsoluteCandidate($value)) {
            return null;
        }
        $parts = parse_url((string) $value);
        if (!self::hasUsableAbsoluteParts($parts)) {
            return null;
        }
        /** @var array{scheme: string, host: string, port?: int, path?: string, query?: string, fragment?: string} $parts */
        $scheme = strtolower($parts['scheme']);
        $host = strtolower($parts['host']);
        if (!self::isAllowedSchemeAndHost($scheme, $host)) {
            return null;
        }
        $port = self::normalizePort($scheme, $parts['port'] ?? null);
        return [
            'scheme' => $scheme,
            'host' => $host,
            'port' => $port,
            'href' => self::buildHref($scheme, $host, $port, $parts),
        ];
    }

    private static function isAbsoluteCandidate(mixed $value): bool
    {
        if (!is_string($value) || strlen($value) > self::MAX_LENGTH) {
            return false;
        }
        if (preg_match('/[\x00-\x20\x7f\\\\]/', $value) === 1) {
            return false;
        }
        return preg_match('#^https?://[^/]#i', $value) === 1;
    }

    /**
     * @param array<string, mixed>|false $parts
     */
    private static function hasUsableAbsoluteParts(array|false $parts): bool
    {
        if ($parts === false || !isset($parts['scheme'], $parts['host'])) {
            return false;
        }
        return !isset($parts['user']) && !isset($parts['pass']);
    }

    private static function isAllowedSchemeAndHost(string $scheme, string $host): bool
    {
        if ($scheme === 'https') {
            return true;
        }
        return $scheme === 'http' && self::isLoopbackHost($host);
    }

    /**
     * @param array{path?: string, query?: string, fragment?: string} $parts
     */
    private static function buildHref(string $scheme, string $host, string $port, array $parts): string
    {
        $href = $scheme . '://' . $host . ($port === '' ? '' : ':' . $port) . ($parts['path'] ?? '/');
        if (isset($parts['query'])) {
            $href .= '?' . $parts['query'];
        }
        if (isset($parts['fragment'])) {
            $href .= '#' . $parts['fragment'];
        }
        return $href;
    }

    /**
     * @param array{scheme: string, host: string, port: string} $normalized
     */
    private function matchesAllowedOrigin(array $normalized): bool
    {
        foreach ($this->matchers as $matcher) {
            if (self::matcherMatches($matcher, $normalized['scheme'], $normalized['host'], $normalized['port'])) {
                return true;
            }
        }
        return false;
    }

    /**
     * @param array{protocol: string, host: ?string, suffix: ?string, port: string} $matcher
     */
    private static function matcherMatches(array $matcher, string $scheme, string $host, string $port): bool
    {
        if ($matcher['protocol'] !== $scheme || $matcher['port'] !== $port) {
            return false;
        }
        if ($matcher['host'] !== null) {
            return $matcher['host'] === $host;
        }
        $suffix = (string) $matcher['suffix'];
        return strlen($host) > strlen($suffix) && str_ends_with($host, $suffix);
    }

    private function matchesAllowedCallback(string $href): ?string
    {
        if ($this->isAllowed !== null && ($this->isAllowed)($href) === true) {
            return $href;
        }
        return null;
    }

    private static function normalizePort(string $scheme, ?int $port): string
    {
        if ($port === null || ($scheme === 'https' && $port === 443) || ($scheme === 'http' && $port === 80)) {
            return '';
        }
        return (string) $port;
    }

    /** @return array{protocol: string, host: ?string, suffix: ?string, port: string} */
    private static function compile(mixed $entry): array
    {
        $entryString = self::requireOriginEntryString($entry);
        $wildcard = preg_match('#^(https?)://\*\.(.+)$#i', $entryString, $m) === 1;
        $parts = self::parseOriginEntry($entryString, $wildcard, $m[1] ?? '', $m[2] ?? '');
        $scheme = strtolower($parts['scheme']);
        $host = strtolower($parts['host']);
        self::assertAllowedOriginScheme($entryString, $scheme, $host, $wildcard);
        $port = self::normalizePort($scheme, $parts['port'] ?? null);
        if (!$wildcard) {
            return ['protocol' => $scheme, 'host' => $host, 'suffix' => null, 'port' => $port];
        }
        return ['protocol' => $scheme, 'host' => null, 'suffix' => self::wildcardSuffix($entryString, $host), 'port' => $port];
    }

    private static function requireOriginEntryString(mixed $entry): string
    {
        if (is_string($entry) && trim($entry) !== '') {
            return $entry;
        }
        throw new AnointedSsoException('config', 'allowedReturnOrigins entries must be non-empty strings');
    }

    /**
     * @return array{scheme: string, host: string, port?: int}
     */
    private static function parseOriginEntry(string $entry, bool $wildcard, string $scheme, string $rest): array
    {
        $parseable = $wildcard ? $scheme . '://' . self::PLACEHOLDER . $rest : $entry;
        $parts = parse_url($parseable);
        if ($parts === false || !isset($parts['scheme'], $parts['host'])) {
            throw new AnointedSsoException('config', "allowedReturnOrigins entry {$entry} is not a URL origin");
        }
        if (self::hasOriginExtraParts($parts)) {
            throw new AnointedSsoException('config', "allowedReturnOrigins entry {$entry} must be a bare origin");
        }
        /** @var array{scheme: string, host: string, port?: int} $parts */
        return $parts;
    }

    /**
     * @param array<string, mixed> $parts
     */
    private static function hasOriginExtraParts(array $parts): bool
    {
        return isset($parts['user']) || isset($parts['pass']) || isset($parts['query']) || isset($parts['fragment'])
            || (isset($parts['path']) && $parts['path'] !== '/');
    }

    private static function assertAllowedOriginScheme(string $entry, string $scheme, string $host, bool $wildcard): void
    {
        if ($scheme === 'https') {
            return;
        }
        if ($scheme === 'http' && !$wildcard && self::isLoopbackHost($host)) {
            return;
        }
        throw new AnointedSsoException('config', "allowedReturnOrigins entry {$entry} must use https (http only for localhost)");
    }

    private static function wildcardSuffix(string $entry, string $host): string
    {
        $base = substr($host, strlen(self::PLACEHOLDER));
        if (!str_contains($base, '.') || str_starts_with($base, '.') || str_contains($base, '*')) {
            throw new AnointedSsoException('config', "allowedReturnOrigins wildcard {$entry} must name a domain like *.example.com");
        }
        return '.' . $base;
    }
}

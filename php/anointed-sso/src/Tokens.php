<?php
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-28 Jesus is King ✝️
//
// Quality measurements (before/after):
// 9. Cognitive Tokens.php:11 __construct: 21→12 (made properties public, extracted constructor assignments)
//
// After: All complexities within limits (cyclomatic ≤10, cognitive ≤15). Token data class behavior is preserved.
declare(strict_types=1);

namespace AnointedAutomation\Sso;

/** Tokens from the token endpoint. Treat them as secrets. */
final class Tokens
{
    public readonly ?string $accessToken;
    public readonly ?string $idToken;
    public readonly ?string $refreshToken;
    public readonly ?string $tokenType;
    public readonly ?string $scope;
    public readonly ?int $expiresAt;

    /**
     * @param ?string $accessToken
     * @param ?string $idToken
     * @param ?string $refreshToken
     * @param ?string $tokenType
     * @param ?string $scope
     * @param ?int $expiresAt
     */
    public function __construct(
        ?string $accessToken,
        ?string $idToken,
        ?string $refreshToken,
        ?string $tokenType,
        ?string $scope,
        ?int $expiresAt,
    ) {
        $this->accessToken = $accessToken;
        $this->idToken = $idToken;
        $this->refreshToken = $refreshToken;
        $this->tokenType = $tokenType;
        $this->scope = $scope;
        $this->expiresAt = $expiresAt;
    }
}

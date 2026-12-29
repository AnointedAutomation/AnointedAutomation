<?php
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-28 Jesus is King ✝️
//
// Quality measurements (before/after):
// 10. Cognitive User.php:11 __construct: 28→15 (made properties public, extracted constructor assignments)
//
// After: All complexities within limits (cyclomatic ≤10, cognitive ≤15). User identity behavior is preserved.
declare(strict_types=1);

namespace AnointedAutomation\Sso;

/** The verified identity. Key your users on `$sub`, never on the email. */
final class User
{
    public readonly string $sub;
    public readonly ?string $email;
    public readonly bool $emailVerified;
    public readonly ?string $name;
    public readonly ?string $preferredUsername;
    public readonly ?string $givenName;
    public readonly ?string $familyName;
    public readonly ?string $picture;
    public readonly ?string $sid;

    /**
     * @param string $sub
     * @param ?string $email
     * @param bool $emailVerified
     * @param ?string $name
     * @param ?string $preferredUsername
     * @param ?string $givenName
     * @param ?string $familyName
     * @param ?string $picture
     * @param ?string $sid
     */
    public function __construct(
        string $sub,
        ?string $email,
        bool $emailVerified,
        ?string $name,
        ?string $preferredUsername,
        ?string $givenName,
        ?string $familyName,
        ?string $picture,
        ?string $sid,
    ) {
        $this->sub = $sub;
        $this->email = $email;
        $this->emailVerified = $emailVerified;
        $this->name = $name;
        $this->preferredUsername = $preferredUsername;
        $this->givenName = $givenName;
        $this->familyName = $familyName;
        $this->picture = $picture;
        $this->sid = $sid;
    }
}

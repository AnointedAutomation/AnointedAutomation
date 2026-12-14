// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The committed DKIM test keys, the same ones the .NET tests use. Each is a throwaway public key; the private half was
 * discarded after generation.
 */
export const Rsa2048 =
  "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAnPEHe6sC0r7zG5PFTDFJ6rilxJ81MwYSJug+OhBOKGLFYJcQqzE7G7xBeLayw/IdPU4dR4IklwzTC0KBbaGcJRlKr6dVYHcsifwXMaxqNhLUFd+SIyMfpMVVcjCYIAzZ99hNI5g3plw3/n/Z06KD1fLqIwoQWnFbPJYnohvqECV4QWuszgNrY5taWbhUC0NTRE9VT5l84jOWLi7LWiCQ0BaarFG2K1ObNPSzHQYblRld8K0yoTxvna5cG5efhi6eD9FnjrY7+BLdOeS/1PtpUp7oKsQJKQ3oPJWO/FbxZ6OQAxPC0UEH0MO3pq3sSnQqs/+lDpy3CuC8/aS71HjliQIDAQAB";

/** A 1024-bit RSA SubjectPublicKeyInfo, base64: accepted, but under the recommended size. */
export const Rsa1024 =
  "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQDYa96FnWIjga+lUSLftK9LAHcMDBk1VNjN90BNm5DsX+QpKgw+7X9FBrfaYcB5P/EIrBbyz/YlfLeU5gE1kAsvUI/bL9Vg296IXX4YxvWKv9b0MTyg94b/I+vacJIVj60q03hKIc1T6NcJjHGozGZyNH0FSUUS0ar9grj6gyOzOwIDAQAB";

/** A 512-bit RSA SubjectPublicKeyInfo, base64: under the 1024-bit minimum. */
export const Rsa512 =
  "MFwwDQYJKoZIhvcNAQEBBQADSwAwSAJBAMeCmTmBhCH15KKmCt7qXsxw/rI74gh+1QiSofWCH9vLzsjaqPH08BfCrE2tn8YeKIzqLB1q1lWJ4Ipd5PN/B1UCAwEAAQ==";

/** The raw 32-byte ed25519 public key, base64: the last 32 bytes of its DER SubjectPublicKeyInfo. */
export const Ed25519 = "kkzu0gdbfqE01LFyew2jpDQHaJ8m6tKiTAkRDZ84McE=";

/** Text that is not base64, for the syntax finding. */
export const BadBase64 = "@@not base64@@";

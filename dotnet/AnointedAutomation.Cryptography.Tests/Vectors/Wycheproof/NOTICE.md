# Wycheproof test vectors

The original six `*_test.json` files in this folder are unmodified copies of the Project Wycheproof test vectors, downloaded once
from the source repository and committed. Tests never fetch them at run time.

- Source: https://github.com/C2SP/wycheproof
- Commit: `c0cfeee0654850a5f407628a00381e6e685227cd`
- Folder: `testvectors_v1/`
- Files: `x25519_test.json`, `ed25519_test.json`, `hkdf_sha256_test.json`, `pbkdf2_hmacsha256_test.json`,
  `pbkdf2_hmacsha512_test.json`, `aes_gcm_test.json`
- Changes: none. The files are byte-for-byte identical to the upstream files at the commit above.
- License: Apache License 2.0. The full license text is in `LICENSE-APACHE-2.0.txt` in this folder, as redistribution of
  these files requires.

This notice covers all seven data files below. The AnointedAutomation source code in this repository is MIT licensed, like
the rest of the repository.

The additional `chacha20_poly1305_test.json` is the unmodified Wycheproof file from the source repository above
(https://github.com/C2SP/wycheproof), sharing the Apache 2.0 license. It is byte-for-byte identical to the upstream
file at the same revision as the other six files (commit `c0cfeee0654850a5f407628a00381e6e685227cd`,
folder `testvectors_v1/`).

## Verification policy

Every later cryptography issue verifies its implementation against these files using the rules below.

- **X25519**: compute per RFC 7748 for every case. If the expected shared secret is 32 zero bytes the implementation
  must return failure; otherwise it must equal the expected value. This covers all `valid` and `acceptable` cases.
- **Ed25519** (strict verification): `valid` must verify, `invalid` must not verify, `acceptable` with the
  `SmallOrderPublicKey` flag must not verify, and `acceptable` with only the `MixedOrderPublicKey` flag is run and must
  return without throwing (no outcome is asserted).
- **PBKDF2, HKDF and AES-GCM**: `valid` must match, `invalid` must fail, and `acceptable` is treated as `valid` when its
  parameters are within what our API accepts and as rejected otherwise.

# Chat and cryptography security review

This page is the release gate review of the hand written cryptography library and the end to end encrypted
chat relay. It records what was checked, the evidence for each claim, and the release decision.

- Reviewer role: `security-auditor`.
- Review date: 2026-12-09.
- Reviewed commit: `fcd2f57b7653b59fa107f871ab58d65c8d88b221`.
- Related issue: AnointedAutomation/AnointedAutomation#743, part of AnointedAutomation/AnointedAutomation#736.
- The reviewer files issues and reports; the reviewer does not fix code. Fixes belong in separate issues owned by a
  Software Engineer.

## 1. Scope and version

Code under review at the reviewed commit, with the last commit that touched each folder:

| Folder | Last commit touching the folder | What it holds |
| --- | --- | --- |
| `dotnet/AnointedAutomation.Cryptography/` | `3bdc5f5c1b87cdab6f30827495b677e479e88971` | X25519, Ed25519, HKDF, PBKDF2, AES-GCM wrapper, envelope, channel, device link, franking, backup, wire encoding |
| `dotnet/AnointedAutomation.Cryptography.Tests/` | `3bdc5f5c1b87cdab6f30827495b677e479e88971` | unit, vector, fuzz, timing, structure and zeroing tests |
| `dotnet/AnointedAutomation.Cryptography.Tests/Vectors/` | `3bdc5f5c1b87cdab6f30827495b677e479e88971` | Wycheproof corpus and our own regression vectors |
| `dotnet/AnointedAutomation.Voice/Chat/` | `07093b435fb5d056144f5f5e664e53d594e94c48` | chat relay server, frame codec, store seam, in memory store, abuse report types |
| `dotnet/AnointedAutomation.Voice/Media/` | `07093b435fb5d056144f5f5e664e53d594e94c48` | media cipher and media frame assembler |
| `dotnet/AnointedAutomation.Chat.Mongo/` | absent | the folder does not exist at the reviewed commit |

`dotnet/AnointedAutomation.Chat.Mongo/` is in the issue scope but is not in this repository. The remark on
`IChatStore` in `dotnet/AnointedAutomation.Voice/Chat/IChatStore.cs` says the MongoDB implementation lives in the
hosting repository, and `InMemoryChatStore` is the implementation in this repository. This review therefore covers
`IChatStore` and `InMemoryChatStore` and cannot cover a Mongo store.

Test results on the reviewed commit, run from `dotnet/`:

```
dotnet test AnointedAutomation.Cryptography.Tests/AnointedAutomation.Cryptography.Tests.csproj --configuration Release
Passed!  - Failed:     0, Passed:   186, Skipped:     0, Total:   186, Duration: 21 s - AnointedAutomation.Cryptography.Tests.dll (net10.0)

dotnet test AnointedAutomation.Voice.Tests/AnointedAutomation.Voice.Tests.csproj --configuration Release
Passed!  - Failed:     0, Passed:   204, Skipped:     0, Total:   204, Duration: 4 s - AnointedAutomation.Voice.Tests.dll (net10.0)
```

`dotnet test` of `AnointedAutomation.Chat.Mongo.Tests` was not run: there is no such project at the reviewed commit
(see the scope table above). This is the one acceptance input this pass cannot supply.

`ZeroingTests` is compiled under `#if DEBUG`, so it does not run in the Release run above. It was run separately on the
same commit:

```
dotnet test AnointedAutomation.Cryptography.Tests/AnointedAutomation.Cryptography.Tests.csproj --configuration Debug --filter "FullyQualifiedName~ZeroingTests"
7 passed, 0 failed
```

Result: not checked (`dotnet/AnointedAutomation.Chat.Mongo.Tests` does not exist in this repository at the reviewed commit, so its `dotnet test` summary cannot be pasted; every other input in this section was run on the reviewed commit).

## 2. Constant time

Every method below handles a secret (a private key, a shared secret, a MAC, a tag, a password or a derived key).
For each one the review states that it has no secret dependent branch, index or early exit, and names the evidence:

- **IL scan**: `dotnet/AnointedAutomation.Cryptography.Tests/ConstantTimeStructureTests.cs`, test
  `MarkedMethods_ContainOnlyLoopCounterBranches`, which reads the IL of every `[SecretDependent]` method and rejects a
  `switch` or a conditional branch other than a loop counter comparison. Result on this commit: passed, 35 marked
  methods, zero violations.
- **Attribute**: `[SecretDependent]` in `dotnet/AnointedAutomation.Cryptography/SecretDependentAttribute.cs`.
- **Reading**: the reviewer read the method body. Used for methods that only call the base class library, that branch
  on public data, or that are already covered by the IL scan.

### X25519, field and scalar arithmetic

| Method | Secret handled | Evidence |
| --- | --- | --- |
| `X25519.TryAgree` | private key, peer public key, shared secret | attribute, IL scan, reading |
| `X25519.AgreeCore` | private key, shared secret | attribute, IL scan, reading |
| `X25519.ScalarMultiplyCore` | scalar, shared secret | attribute, IL scan, reading |
| `X25519.PublicKeyFromPrivate` | private key | attribute, IL scan |
| `X25519.GenerateKeyPair` | private key | attribute, IL scan |
| `Field25519.Zero`, `One`, `Add`, `Sub`, `Negate`, `Mul`, `Square`, `MulSmall` | field elements of the scalar multiplication | attribute, IL scan |
| `Field25519.ConditionalSwap`, `Select` | conditional selection on a secret bit | attribute, IL scan. Both are the constant time branch replacement |
| `Field25519.FromBytes`, `ToBytes`, `Invert`, `PowSqrtExponent`, `Carry` | field elements | attribute, IL scan |
| `Edwards25519.Add`, `Double`, `Select`, `MultiplyBase`, `Multiply` | point coordinates derived from a secret scalar | attribute, IL scan |
| `Scalar25519.Reduce`, `MultiplyAdd`, `MultiplyWide`, `Read`, `Write`, `ConditionalSubtract` | scalars | attribute, IL scan |

`Field25519.ConditionalSwap` and `Field25519.Select` take a `ulong` mask and use it arithmetically. The IL scan accepts
that because the method contains no conditional branch. `X25519.TryAgree` returns `false` for a low order peer public
key; that check depends on the peer public key, which is public input, not on the private key.

### Symmetric keys, derived keys and plaintext

| Method | Secret handled | Evidence |
| --- | --- | --- |
| `AesGcm256.Seal`, `AesGcm256.TryOpen` | 32 byte key | reading: length checks on public spans, then `System.Security.Cryptography.AesGcm`. The tag comparison is the platform implementation |
| `Hkdf.DeriveSha256` | input keying material, output key | reading: one call to `HKDF.DeriveKey`. No branch on key material |
| `Pbkdf2.DeriveSha256`, `DeriveSha512`, `Derive` | password bytes, derived key | reading: length and iteration checks on public values, then `Rfc2898DeriveBytes.Pbkdf2`. The pinned password copy is zeroed in `finally` |
| `MessageEnvelope.EncryptForDevices` | ephemeral private key, content key, wrap key, input keying material | reading: `RandomNumberGenerator.Fill`, then `X25519.TryAgree`, `Hkdf.DeriveSha256`, `AesGcm256.Seal`. Every branch is on device identifiers, flags or lengths |
| `MessageEnvelope.Decrypt` | shared secret, wrap key, content key, plaintext | reading: branches are on the wire lengths, the recipient device identifier, the one time prekey flag and the result of fixed time tag checks |
| `ChannelCrypto.EncryptWithRandomness`, `ChannelCrypto.Decrypt` | epoch key, plaintext | reading: one `AesGcm256` call each way, plus `Ed25519.VerifyStrict` on public data |
| `DeviceLink.SealGrantWithKey`, `DeviceLink.TryOpenGrant` | ephemeral private key, shared secret, grant key, grant | reading: `X25519.TryAgree`, `Hkdf.DeriveSha256`, `AesGcm256` |
| `BlobCrypto.SealWithNonce`, `BlobCrypto.TryOpen` | 32 byte key, plaintext | reading: `AesGcm256` only |
| `RecoveryBackup.SealWithSalt`, `RecoveryBackup.TryOpen` | derived key, plaintext | reading: `Pbkdf2` then `AesGcm256`, branches on the format byte |
| `BackupContainer.OpenCore`, `TryOpenSegment` | derived key, segment plaintext | reading: `Pbkdf2` then `AesGcm256`, branches on the header fields |
| `MessageFranking.ComputeCommitment`, `VerifyReport` | franking key, commitment | reading: `HMACSHA256.HashData` and `CryptographicOperations.FixedTimeEquals` for every comparison |
| `MessageFranking.TryOpen` | franking key | reading: length check then a copy |
| `ChannelKeyring.TryGetKey`, `Set`, `Prune`, `Dispose` | epoch keys | reading: dictionary lookups on the public epoch number |
| `IdentityKeys` private key accessors, `Sign`, `PublicKey` | identity private key | reading plus `Ed25519.Sign` (attribute, IL scan) |
| `MediaCipher.SealAudio`, `TryOpenAudio`, `SealMediaFragment`, `TryOpenMediaFragment` | sender key, Opus or media plaintext | reading: branches on sequence or frame counters, lengths and the public sender identifier, then `AesGcm256` |

Timing test. `TimingSmokeTests.TryAgree_TwoDifferentPrivateKeys_HasWelchTBelowTen` was run ten times on this commit.
The absolute Welch t statistic of each run:

| Run | Absolute Welch t |
| --- | --- |
| 1 | 0.812 |
| 2 | 1.057 |
| 3 | 0.546 |
| 4 | 0.149 |
| 5 | 0.136 |
| 6 | 0.507 |
| 7 | 0.887 |
| 8 | 0.142 |
| 9 | 0.994 |
| 10 | 0.288 |

Every value is below the test limit of 10, so the acceptance condition holds.

Result: pass

## 3. Primitives

Standard vectors, run by `dotnet/AnointedAutomation.Cryptography.Tests/X25519Tests.cs`, `Ed25519Tests.cs`,
`HkdfTests.cs`, `Pbkdf2Tests.cs` and `AesGcm256Tests.cs`:

| Primitive | Standard | Vector file or source | Cases | Outcome |
| --- | --- | --- | --- | --- |
| X25519 | RFC 7748 | section 5.2 scalar multiplication vectors, the 1 and 1000 iteration vectors, the 1000000 iteration vector, and section 6.1 Diffie-Hellman example | 8 tests | pass |
| Ed25519 | RFC 8032 | section 7.1 vectors Test1, Test2, Test3, Test1024, TestShaAbc, plus the strict verification rules | 10 tests | pass |
| HKDF-SHA-256 | RFC 5869 | appendix A.1, A.2, A.3 | 3 cases, 4 tests | pass |
| PBKDF2-HMAC-SHA-256 | RFC 7914 | section 11 vectors (one iteration and 80000 iterations) | 2 vectors, 6 tests | pass |
| AES-256-GCM | NIST SP 800-38D | test cases 13, 14, 15, 16 | 4 cases, 7 tests | pass |

The RFC 7748 million iteration vector only runs when `RUN_SLOW_VECTORS=1`. It was run for this review on this commit
and passed in 2 minutes 2 seconds, so no standard vector is left unverified:

```
RUN_SLOW_VECTORS=1 dotnet test ... --filter "FullyQualifiedName~Iterate_OneMillionIterations"
Passed X25519Tests.Iterate_OneMillionIterations_WhenSlowVectorsEnabled_ReturnsExpectedOutput [2 m 2 s]
```

Wycheproof vectors, run by `dotnet/AnointedAutomation.Cryptography.Tests/WycheproofTests.cs` against the six files in
`dotnet/AnointedAutomation.Cryptography.Tests/Vectors/Wycheproof/`:

| File | Cases | Result distribution | Cases skipped |
| --- | --- | --- | --- |
| `x25519_test.json` | 518 | 264 valid, 254 acceptable | 0 |
| `ed25519_test.json` | 210 | 117 valid, 64 invalid, 29 acceptable | 21 assertions not made (see below) |
| `hkdf_sha256_test.json` | 86 | 83 valid, 3 invalid | 0 |
| `aes_gcm_test.json` | 316 | 229 valid, 87 invalid | 250 verified as rejected only (see below) |
| `pbkdf2_hmacsha256_test.json` | 60 | 60 valid | 0 |
| `pbkdf2_hmacsha512_test.json` | 58 | 58 valid | 0 |

Every Wycheproof case that is not verified against its published wire value, and the reason from the verification
policy in `Vectors/Wycheproof/NOTICE.md`:

1. `ed25519_test.json`, tcId 160 to 180, 21 cases, all flagged `MixedOrderPublicKey` only. Policy: "`acceptable` with
   only the `MixedOrderPublicKey` flag is run and must return without throwing (no outcome is asserted)". The test runs
   them and does not assert a verification outcome, so the crash freedom is proven but the accept or reject answer is
   not pinned.
2. `aes_gcm_test.json`, 250 cases in 43 test groups whose key size is not 256 bits or whose IV length is not 96 bits.
   Policy: "`acceptable` is treated as `valid` when its parameters are within what our API accepts and as rejected
   otherwise". `AesGcm256` accepts only a 32 byte key and a 12 byte nonce, so these cases are asserted to be rejected
   with `ArgumentException` instead of being decrypted. The remaining 66 cases in the 256 bit key and 96 bit IV groups
   are verified byte for byte in both directions.
3. The eight `ed25519_test.json` cases with `SmallOrderPublicKey` (tcId 152 to 159) are not skipped: the strict policy
   requires them not to verify, and the test asserts that.

Result: pass

## 4. Randomness

Every call site of random bytes in the reviewed code, all from `RandomNumberGenerator`:

| File and line | Value |
| --- | --- |
| `Cryptography/ChannelKeyring.cs:144` | new epoch key |
| `Cryptography/MessageEnvelope.cs:287` | ephemeral X25519 private key |
| `Cryptography/MessageEnvelope.cs:288` | per message content key |
| `Cryptography/MessageEnvelope.cs:289` | content nonce |
| `Cryptography/MessageEnvelope.cs:293` | one wrap nonce per recipient |
| `Cryptography/IdentityKeys.cs:45` | identity seed |
| `Cryptography/IdentityKeys.cs:166` | signed prekey private key |
| `Cryptography/IdentityKeys.cs:270` | one time prekey private key |
| `Cryptography/IdentityKeys.cs:406` | registration id, `RandomNumberGenerator.GetInt32(1, 16384)` |
| `Cryptography/X25519.cs:32` | X25519 private key, from `X25519.GenerateKeyPair` |
| `Cryptography/MessageFranking.cs:41` | franking key |
| `Cryptography/BackupContainer.cs:105` | backup salt |
| `Cryptography/BackupContainer.cs:106` | backup nonce prefix |
| `Cryptography/BackupContainer.cs:147` | backup nonce prefix for a direct key |
| `Cryptography/ChannelCrypto.cs:54` | channel message nonce |
| `Cryptography/ChannelCrypto.cs:56` | channel message id |
| `Cryptography/BlobCrypto.cs:40` | blob key |
| `Cryptography/BlobCrypto.cs:67` | blob nonce |
| `Cryptography/BlobCrypto.cs:195` | recovery backup salt |
| `Cryptography/BlobCrypto.cs:196` | recovery backup nonce |
| `Cryptography/DeviceLink.cs:69` | link request private key |
| `Cryptography/DeviceLink.cs:70` | link request nonce |
| `Cryptography/DeviceLink.cs:252` | grant ephemeral private key |
| `Cryptography/DeviceLink.cs:291` | grant nonce |
| `Voice/Media/MediaCipher.cs:84` | media stream id |

```
grep -rn "new Random" dotnet/AnointedAutomation.Cryptography dotnet/AnointedAutomation.Voice/Chat dotnet/AnointedAutomation.Voice/Media
```
prints nothing (exit status 1). There is no `Random`, no time based seed and no clock used as entropy anywhere in the
reviewed code. `RandomNumberGenerator` is the operating system CSPRNG, which is the correct source on every supported
platform.

Result: pass

## 5. Nonces and IVs

Every AES-GCM call site and how its nonce is built:

**Envelope, `MessageEnvelope.EncryptForDevices`.** Two kinds of wrap.

- The content ciphertext uses `randomness.ContentNonce`, 12 random bytes from `RandomNumberGenerator.Fill`
  (`MessageEnvelope.cs:289`), under `randomness.ContentKey`, which is also 12 and 32 fresh random bytes for that one
  message. A nonce can only repeat if the same random 32 byte content key repeats (a 96 bit nonce collision under a
  fixed key is smaller still, but a repeated key is the binding term), so for `q` messages the chance of a repeated
  key is at most `q^2 / 2^257`, which is negligible at any realistic message count.
- The content key wrap for each recipient uses a separate random 12 byte nonce per recipient
  (`MessageEnvelope.cs:293`), under a wrap key derived from a fresh ephemeral X25519 key pair and the recipient prekey.
  The ephemeral private key is fresh per envelope, so each wrap key is used for exactly one wrap.

**Channel, `ChannelCrypto.Encrypt`.** A fresh random 12 byte nonce (`ChannelCrypto.cs:54`) and a fresh random 16 byte
message id (`ChannelCrypto.cs:56`) per message, under the newest keyring epoch key. With a 96 bit random nonce the
collision probability after `q` messages under one epoch key is at most `q^2 / 2^97`: about `6.3e-18` at one million
messages and about `1.2e-10` at `2^32` messages, the GCM message limit for one key. The epoch key rotation in
`ChannelKeyring` bounds `q` in practice.

**Media, `MediaCipher`.** The nonce is built from a stream identifier and a counter, not drawn at random:

- Audio: `[streamId u32][sequence u32][0x00000000]`, `MediaCipher.BuildAudioNonce`.
- Media fragment: `[streamId u32][frameId u32][fragmentIndex u16][track u8][0x00]`, `MediaCipher.BuildMediaNonce`.

The two spaces cannot collide: the audio nonce always has byte 10 equal to 0, and a media nonce has byte 10 equal to
the track, which is 1 (camera) or 2 (screen share). `CheckAudioSequence` and `CheckFragment` refuse a repeated or
backwards counter, and reaching `uint.MaxValue` throws so the caller starts a new epoch with a new cipher and a new
stream id. Within one stream, one key and one track, no nonce can repeat.

The remaining risk is the 32 bit stream id. `MediaCipher.NewStreamId` draws 4 random bytes, and a sender creates a new
cipher (and therefore a new stream id) on every connection and every epoch change, all under the same per sender key
derived from the epoch voice channel key and the sender user id. If a sender creates `n` streams under one key, the
probability that two stream ids collide is the birthday probability `1 - exp(-n (n - 1) / 2^33)`, which is at most
the union bound `n (n - 1) / 2 / 2^32`:

| Streams by one sender under one key | Collision probability |
| --- | --- |
| 100 | 1.2e-6 |
| 1000 | 1.2e-4 |
| 10000 | 1.2e-2 |
| 65536 | 3.9e-1 |

Two colliding stream ids under the same sender key would reuse a `(streamId, sequence)` nonce pair and break GCM
confidentiality and integrity for the affected packets. The risk is real but bounded by how often one sender
reconnects within one epoch: at 10000 reconnects within a single epoch key the chance is about 1 in 100, and a
platform that rotates the voice channel key per call or per session keeps `n` in the tens. The code comments in
`MediaCipher` record the rule ("a sender creates a new cipher and a new stream id on every connection and every epoch
change"), and the epoch rotation is the control that keeps the probability low. The reviewer records this as an
accepted residual risk, not a defect: widening the stream id or deriving it from the connection would reduce it
further, and that is a design change for a later issue.

Result: pass

## 6. Key zeroing

Every array that holds key material or plaintext is allocated through `SecretBuffer.Allocate`
(`dotnet/AnointedAutomation.Cryptography/SecretBuffer.cs`), which uses
`GC.AllocateUninitializedArray<byte>(length, pinned: true)`, and is cleared with `CryptographicOperations.ZeroMemory`
in a `finally`. In debug builds `SecretTrace` records every allocation so a test can prove the buffers are zero after
the operation returns.

Evidence, `dotnet/AnointedAutomation.Cryptography.Tests/ZeroingTests.cs`, all 7 tests passed on this commit in the
Debug configuration:

- `EncryptForDevices_AfterReturn_ZeroesEverySecretBuffer`
- `Decrypt_AfterReturn_ZeroesEverySecretBuffer`
- `RecoveryBackupSeal_AfterReturn_ZeroesEverySecretBuffer`
- `BackupContainerSeal_AfterReturn_ZeroesEverySecretBuffer`
- `ChannelEncrypt_AfterReturn_ZeroesEverySecretBuffer`
- `ChannelKeyringDispose_AfterReturn_ZeroesEveryKey`
- `ChannelKeyringPrune_AfterReturn_ZeroesRemovedKeys`

Copies of a secret into a `string`, `List<byte>` or a LINQ result:

```
grep -rn "GetString(" dotnet/AnointedAutomation.Cryptography/*.cs
grep -rn "ToList()" dotnet/AnointedAutomation.Cryptography/*.cs
```

`ToList()` has no match. Every `GetString` call converts a user identifier, a device identifier, a conversation
identifier or a replay ledger key, never key material or plaintext: `ChannelCrypto.cs:362`, `ChannelCrypto.cs:391`,
`DeviceLink.cs:208`, `MessageEnvelope.cs:705`, `MessageEnvelope.cs:812`, `MessageEnvelope.cs:824`,
`MessageEnvelope.cs:838`, `ReplayLedger.cs:211`.

Two exceptions were found and are recorded in section 12.

- Finding F-1: on the signature failure path of `MessageEnvelope.Decrypt` the decrypted content copy is not zeroed.
  `MessageEnvelope.cs:849` allocates `byte[] content = wrapper.AsSpan(wrapperOffset, contentLength).ToArray();`, the
  `finally` at `MessageEnvelope.cs:870` to `MessageEnvelope.cs:876` zeroes `ikm`, `wrapKey`, `contentKey` and
  `wrapper` at `MessageEnvelope.cs:872` to `MessageEnvelope.cs:875`, but not `content`, and `MessageEnvelope.cs:860`
  throws `EnvelopeError.SignatureInvalid` before the array is handed to the caller. The array is left on the heap
  unzeroed.
- Finding F-2: the password overloads take the password as a `string`, so the password copy inside that string cannot
  be zeroed by the library. The library itself never converts secret bytes to a string, and it encodes the password
  into a pinned array that it does zero, but the caller supplied string remains in the heap for the life of the
  reference. Affected: `Pbkdf2.cs:32`, `Pbkdf2.cs:47`, `Pbkdf2.cs:89`, `BlobCrypto.cs:176`, `BlobCrypto.cs:209`,
  `BlobCrypto.cs:252`, `BackupContainer.cs:81`, `BackupContainer.cs:168`, `BackupContainer.cs:208`.

Both are filed as issues: F-1 is AnointedAutomation/AnointedAutomation#823 and F-2 is
AnointedAutomation/AnointedAutomation#824, each labelled `security` plus `severity:low`.

Because F-1 is a real exception to "every array that holds a secret is pinned and zeroed", this section does not pass.

Result: fail

## 7. Verification order and error oracles

**`MessageEnvelope.Decrypt`** (`MessageEnvelope.cs:614`) checks in this order:

1. The signed prekey private key length, then the minimum envelope length. `Malformed`.
2. The format byte. `UnsupportedFormat`.
3. The recipient count against `MaxRecipients` and zero. `Malformed`, `NoRecipientEntry`.
4. Each recipient entry: identifier length, one time flag bits, nonce and wrapped key bounds. `Malformed`.
5. Whether an entry matches this device id. `NoRecipientEntry` when none does.
6. The ciphertext length, the `MaxCiphertextLength` bound and the exact total length. `Malformed`.
7. `X25519.TryAgree` against the ephemeral public key. `LowOrderPoint` when the point is low order.
8. The one time prekey lookup, then the second `X25519.TryAgree`. `UnknownOneTimePrekey`, `LowOrderPoint`.
9. The content key unwrap. `WrapAuthFailed`.
10. The content open. `ContentAuthFailed`.
11. The wrapper fields, then the sender user id, device id, conversation id and content length. `Malformed`.
12. `Ed25519.VerifyStrict` over the whole authenticated envelope. `SignatureInvalid`.
13. Return the sender identity, identifiers and content.

The signature is verified last because the sender identity key is inside the encrypted wrapper: the recipient learns
the claimed identity by decrypting, and only then can verify that identity signed the envelope. Nothing is returned
to the caller before step 12 succeeds. Steps 7 to 10 run on the secret material and every failure aborts before the
plaintext is exposed.

**`ChannelCrypto.Decrypt`** (`ChannelCrypto.cs:191`) checks in this order: structural `Parse` (format, epoch, nonce,
user id, device id, message id, lengths), `UnsupportedFormat`, the epoch key lookup (`UnknownEpoch`), the sender
Ed25519 signature (`SignatureInvalid`), the AES-GCM open (`ContentAuthFailed`), and only then the replay ledger claim
(`Replay`). A message that fails authentication can never enter the replay ledger, and the ledger is claimed only
after the content authenticated, so a forged message cannot consume a message id.

Error oracles to a remote party: none of these error values is transmitted. `EnvelopeException` and
`ChannelOpenResult` are returned to the local caller, which is the intended recipient. The chat relay cannot produce
or observe them because no decrypt function is reachable from relay code (section 9). The distinct error values do
differentiate failure causes for the local caller, which is useful for diagnostics and is not visible to an attacker
across the network.

Result: pass

## 8. Input handling

Fuzz tests in the repository:

- `dotnet/AnointedAutomation.Cryptography.Tests/EnvelopeFuzzTests.cs`, 4 tests, 1000 iterations each, seed 12345:
  envelope, blob and recovery backup inputs.
- `dotnet/AnointedAutomation.Cryptography.Tests/ChannelFuzzTests.cs`, 2 tests: channel wire mutation.

Reviewer run. The reviewer wrote a temporary harness (deleted before this pull request, no product code added), ran
1,000,000 iterations of every `Open*` and `Parse*` function and of the two decrypt entry points, all from a
deterministic generator seeded with 12345, on the reviewed commit. Four targets ran in parallel on four cores, so the
worst case column includes some contention. Columns: iterations, crashes (any exception the function does not document), calls over one second,
`OutOfMemoryException` count, worst single call in milliseconds.

| Function | Iterations | Crashes | Hangs over 1 s | Out of memory | Worst call (ms) |
| --- | --- | --- | --- | --- | --- |
| `AesGcm256.TryOpen` | 1000000 | 0 | 0 | 0 | 58.1 |
| `BackupContainer.TryOpen` | 1000000 | 0 | 0 | 0 | 5.7 |
| `BackupContainer.TryOpenWithKey` | 1000000 | 0 | 0 | 0 | 8.8 |
| `BlobCrypto.TryOpen` | 1000000 | 0 | 0 | 0 | 38.5 |
| `ChannelCrypto.Decrypt` | 1000000 | 0 | 0 | 0 | 16.1 |
| `ChannelCrypto.TryReadHeader` | 1000000 | 0 | 0 | 0 | 12.8 |
| `ChatCodec.TryReadAck` | 1000000 | 0 | 0 | 0 | 13.3 |
| `ChatCodec.TryReadBundle` | 1000000 | 0 | 0 | 0 | 6.5 |
| `ChatCodec.TryReadReport` | 1000000 | 0 | 0 | 0 | 8.3 |
| `ChatCodec.TryReadSend` | 1000000 | 0 | 0 | 0 | 36.2 |
| `ChatCodec.TryReadString` | 1000000 | 0 | 0 | 0 | 10.6 |
| `DeviceLink.TryOpenGrant` | 1000000 | 0 | 0 | 0 | 58.3 |
| `DeviceLink.TryParseUri` | 1000000 | 0 | 0 | 0 | 23.9 |
| `MediaCipher.TryOpenAudio` | 1000000 | 0 | 0 | 0 | 58.2 |
| `MediaCipher.TryOpenMediaFragment` | 1000000 | 0 | 0 | 0 | 55.9 |
| `MessageEnvelope.Decrypt` | 1000000 | 0 | 0 | 0 | 9.2 |
| `MessageFranking.TryOpen` | 1000000 | 0 | 0 | 0 | 12.9 |
| `RecoveryBackup.TryOpen` | 1000000 | 0 | 0 | 0 | 496.5 |
| `WireEncoding.TryFromBase64Strict` | 1000000 | 0 | 0 | 0 | 9.5 |
| `WireEncoding.TryFromHex` | 1000000 | 0 | 0 | 0 | 59.2 |

Every function reports 0 crashes, 0 calls over one second and 0 out of memory. `MessageEnvelope.Decrypt` documents
`EnvelopeException` as an outcome and those were counted as documented, not as crashes. The worst single call is
`RecoveryBackup.TryOpen` at 496.5 ms, which is the deliberate 600000 iteration PBKDF2-HMAC-SHA-512 derivation running
on an input whose format byte matched. It stays under one second, but the cost is real: a caller that exposes a
password based open to untrusted traffic must rate limit it, because one request can always cost one full PBKDF2
derivation.

Result: pass

## 9. Relay metadata and abuse reports

What the chat relay can see and store. Sources: `dotnet/AnointedAutomation.Voice/Chat/ChatRelayServer.cs`,
`ChatQueuedMessage.cs`, `ChatBundle.cs`, `ChatDeviceBundle.cs`, `ChatReport.cs` and `InMemoryChatStore.cs`.

| Item | Seen | Stored | Where |
| --- | --- | --- | --- |
| Account id (user id) | yes, from the validated token | yes, on each queued message and report | `VoiceToken.UserId`, `ChatQueuedMessage.SenderUserId` |
| Device id | yes, the token room id | yes, as the queue key and on each queued message | `VoiceToken.RoomId`, `ChatQueuedMessage.SenderDeviceId` |
| Identity public key | yes, published in the bundle | yes, one per device, fixed on first publish | `InMemoryChatStore.PublishBundleAsync` |
| Signed prekey and its signature | yes | yes | `ChatBundle` |
| One time prekeys | yes, public keys only | yes, one consumed per fetch | `ChatBundle`, `ClaimBundlesAsync` |
| Recipient device ids | yes, plaintext in the Send frame | yes, as the fan out queue keys | `ChatCodec.TryReadSend`, `HandleSendAsync` |
| Envelope size | yes | implied by the stored envelope | `ChatRelayOptions.MaxEnvelopeBytes` |
| Timing | yes, receive time in Unix milliseconds | yes, `ServerTimeMs` on each queued message | `HandleSendAsync` |
| Connection address | yes | held in memory only, per address connection count | `_perAddress` |
| Franking commitment | yes, 32 bytes from the Send frame | yes, on each queued message | `ChatQueuedMessage.Commitment` |
| Franking stamp | computed by the relay | yes, on each queued message | `MessageFranking.ServerStamp` |
| Revealed message and franking key | only for a reported message | yes, in the report queue | `ChatReport.Message`, `ChatReport.FrankingKey`, `SubmitReportAsync` |

What the relay cannot see:

- Message content. The envelope is opaque and is stored and forwarded unchanged (`ChatQueuedMessage.Envelope`).
- Attachment content. Attachments travel as sealed blobs (`BlobCrypto`) inside the same encrypted content.
- Any key. The relay holds only public keys and the franking server key, which is used to stamp and verify reports,
  never to decrypt.
- The conversation identifier when it is sealed. `MessageEnvelope` writes it inside the encrypted wrapper, so only
  envelope recipients read it.
- Which sender identity wrote an envelope before decryption: the sender identity key is inside the encrypted wrapper.

The relay does see the recipient device ids and the sender and device ids in clear, because it must route. That is the
documented metadata trade off of a fan out relay without a sealed sender extension.

No decrypt function is reachable from relay code. The IL scan tests from the dependency issues were re-run on this
commit and passed:

- `dotnet/AnointedAutomation.Voice.Tests/ChatRelayDoesNotReferenceDecryptionTests.cs`, test
  `ChatRelayTypes_ReferenceNoDecryptionType`: every type in the `AnointedAutomation.Voice.Chat` namespace is scanned
  and must not reference `AesGcm256`, `X25519`, `MessageEnvelope`, `ChannelCrypto` or `BackupContainer`.
- `dotnet/AnointedAutomation.Voice.Tests/VoiceRelayDoesNotReferenceMediaCryptoTests.cs`, test
  `VoiceServerTypes_ReferenceNoMediaCrypto`: every type in the `AnointedAutomation.Voice` namespace must not reference
  `MediaCipher`, `MediaFrameAssembler` or `AesGcm256`.

Both are part of the 204 passing Voice tests recorded in section 1.

Result: pass

## 10. Dependencies

`dotnet list dotnet/AnointedAutomation.Cryptography package --include-transitive`:

| Package | Resolved | Kind |
| --- | --- | --- |
| `Microsoft.NET.ILLink.Tasks` | 10.0.16 | auto referenced SDK package, marked `(A)`, build tooling only |

`dotnet list dotnet/AnointedAutomation.Voice package --include-transitive`:

| Package | Resolved | Kind |
| --- | --- | --- |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 11.0.1 | transitive, through `AnointedAutomation.Logging` |
| `Microsoft.Extensions.Logging.Abstractions` | 11.0.1 | transitive, through `AnointedAutomation.Logging` |
| `System.Diagnostics.DiagnosticSource` | 11.0.1 | transitive, through `AnointedAutomation.Logging` |

The cryptography project has no runtime package reference at all: it uses only the base class library
(`System.Security.Cryptography`). The `Microsoft.NET.ILLink.Tasks` entry is the SDK's trimming tooling, is marked
auto referenced, and is not part of the shipped assembly. The Voice entries are Microsoft platform logging and
dependency injection abstractions pulled in by the project reference to `AnointedAutomation.Logging`; they are not
third party cryptography and contain no cryptographic primitive. No third party cryptography package, C library
binding, native blob or vendored primitive is referenced by either project. Test projects reference xunit, the test
SDK and coverlet only, and are not shipped.

Result: pass

## 11. Licensing and independence

| File | License |
| --- | --- |
| `dotnet/AnointedAutomation.Cryptography/AnointedAutomation.Cryptography.csproj` | `<PackageLicenseExpression>MIT</PackageLicenseExpression>` |
| `dotnet/AnointedAutomation.Voice/AnointedAutomation.Voice.csproj` | `<PackageLicenseExpression>MIT</PackageLicenseExpression>` |
| `dotnet/AnointedAutomation.Cryptography.Tests/AnointedAutomation.Cryptography.Tests.csproj` | no license property, `<IsPackable>false</IsPackable>`, nothing is redistributed |
| `dotnet/AnointedAutomation.Voice.Tests/AnointedAutomation.Voice.Tests.csproj` | no license property, `<IsPackable>false</IsPackable>`, nothing is redistributed |

The two projects that ship say MIT. The two test projects do not carry the property and are not packable, so no
artifact is published under any other license.

Vectors:

- `dotnet/AnointedAutomation.Cryptography.Tests/Vectors/Wycheproof/LICENSE-APACHE-2.0.txt`, the full Apache License 2.0
  text, 11357 bytes.
- `dotnet/AnointedAutomation.Cryptography.Tests/Vectors/Wycheproof/NOTICE.md`, which names the source
  `https://github.com/C2SP/wycheproof`, the commit `c0cfeee0654850a5f407628a00381e6e685227cd`, the folder
  `testvectors_v1/`, the six files, states that they are byte for byte unmodified, and carries the verification
  policy.
- `dotnet/AnointedAutomation.Cryptography.Tests/Vectors/Own/README.md` states that the own vectors are generated by
  this code from fixed inputs and are a regression corpus, not an independent proof.

Independence check:

```
grep -rli cipherline dotnet/AnointedAutomation.Cryptography dotnet/AnointedAutomation.Cryptography.Tests dotnet/AnointedAutomation.Voice
```
prints nothing (exit status 1). There is no reference to Cipherline or any other third party implementation.

Sampled source files, with the specification section each one implements and what the reviewer read:

| File | Specification | Reading |
| --- | --- | --- |
| `X25519.cs` | RFC 7748 section 5 | the Montgomery ladder, clamping and the all zero output rejection; written against the RFC, not a copy |
| `Field25519.cs` | RFC 7748 section 5, radix 2^51 field arithmetic | limb layout, carry chain, conditional swap and select; our own structure with our own naming |
| `Scalar25519.cs` | RFC 8032 section 5.1.5 and RFC 7748 section 5 | reduction, multiply add and conditional subtract; matches the RFC arithmetic, no third party header or comment |
| `Edwards25519.cs` | RFC 8032 section 5.1 | point addition, doubling, scalar multiplication and constant time select |
| `Ed25519.cs` | RFC 8032 sections 5.1 and 7.1 | seed expansion, signature and strict verification rules, canonical encoding rejection |
| `AesGcm256.cs` | NIST SP 800-38D | a thin wrapper over `System.Security.Cryptography.AesGcm`, no cipher code of our own |
| `Hkdf.cs` | RFC 5869 | a thin wrapper over `HKDF.DeriveKey` |
| `Pbkdf2.cs` | RFC 8018 section 5.2 | a thin wrapper over `Rfc2898DeriveBytes.Pbkdf2` with the salt and iteration rules |
| `MessageEnvelope.cs` | our wire format, described in the file | the X3DH style wrap, the authenticated header and the signature message |
| `MessageFranking.cs` | our franking construction, described in the file | commitment and stamp with `HMACSHA256` and `FixedTimeEquals` |
| `MediaCipher.cs` | our media format, described in the file | sender key derivation with HKDF and the nonce layout |

None of the sampled files carries a third party copyright header, a third party author comment or an imported source
marker, and each was read against the specification section it implements. The format files
(`MessageEnvelope`, `ChannelCrypto`, `MediaCipher`, `MessageFranking`) implement formats defined in this repository,
so there is no external source to compare them against.

This is a reading by the reviewer, not a plagiarism proof. Independence of authorship and correctness remain the
purpose of the outside audit in section 13.

Result: pass

## 12. Findings

| Number | Severity | File and line | Description | Issue |
| --- | --- | --- | --- | --- |
| F-1 | low | `dotnet/AnointedAutomation.Cryptography/MessageEnvelope.cs:849` (throw at `:860`, `finally` at `:870` to `:876`) | The decrypted content copy is not zeroed when the sender signature fails. `content` is allocated before `Ed25519.VerifyStrict` runs and the `finally` block clears `ikm`, `wrapKey`, `contentKey` and `wrapper` but not `content`, so a plaintext copy is left on the heap when `EnvelopeError.SignatureInvalid` is thrown. The content is attacker supplied on that path, because the attacker constructed the envelope, so the impact is low; the fix is to allocate the copy after the signature verifies or to zero it in the `finally`. | [#823](https://github.com/AnointedAutomation/AnointedAutomation/issues/823) |
| F-2 | low | `dotnet/AnointedAutomation.Cryptography/Pbkdf2.cs:32`, `:47`, `:89`, `BlobCrypto.cs:176`, `:209`, `:252`, `BackupContainer.cs:81`, `:168`, `:208` | The password based APIs take the password as a `string`, so that copy cannot be zeroed. The library encodes the password into a pinned array and zeroes that array, and it never converts key material or plaintext back into a string, but the caller supplied `string` stays on the heap. A `ReadOnlySpan<byte>` password overload would let a caller keep the password in a pinned buffer. | [#824](https://github.com/AnointedAutomation/AnointedAutomation/issues/824) |

Filing record: both findings are filed on the tracker with the `security` label plus their severity label
`severity:low`. F-1 is [AnointedAutomation/AnointedAutomation#823](https://github.com/AnointedAutomation/AnointedAutomation/issues/823)
and F-2 is [AnointedAutomation/AnointedAutomation#824](https://github.com/AnointedAutomation/AnointedAutomation/issues/824).
Each issue body records the file and line, the impact, the fix and the test that proves it, written in the same style
as the tests from AnointedAutomation/AnointedAutomation#737: arrange, act, assert, a method name of the form
`MethodName_Scenario_ExpectedResult`, and a `/// <summary>` on every test. The reviewer does not fix code, so both
issues stay open for a Software Engineer, and section 6 keeps its `fail` until F-1 is fixed.

No `critical` or `high` finding was found in the internal review. There is no finding at all that affects the
cryptographic primitives, the key schedule, the constant time properties, the nonce construction or the relay's
ability to decrypt.

Result: pass

## 13. Outside audit

Outside audit: pending.

The owner decided on 2026-12-08 that an outside cryptography audit is required before the first public release. The
auditor name, the engagement date and the audited commit hashes are supplied by the owner to the reviewer, and are
not available at the time of this review. When the report exists this section records:

- the auditor and the date of the engagement;
- the audited commit hashes;
- the link to the audit report;
- one line per audit finding with its linked `security` issue.

This section is written even though the report is late. The release decision in section 14 waits for it.

Re-review on 2026-12-24: the status is unchanged. No outside audit report has been received, so the auditor, the
engagement date, the audited commit hashes, the report link and the audit findings remain unavailable. This section
still reads `Outside audit: pending`.

Result: not checked (outside audit pending)

## 14. Release decision

Decision: not approved

Date: 2026-12-09; re-review 2026-12-24. Reviewer role: security-auditor.

Reasons, in the order they must be cleared:

1. Section 6 reads `fail` (F-1, the plaintext copy left unzeroed on the signature failure path). F-1 and F-2 are
   filed as `security` plus `severity:low` issues and linked from section 12, which satisfies acceptance criterion 2,
   and acceptance criterion 3 allows an open `low` finding when it is linked. Section 6 turns `pass` when F-1 is
   fixed in AnointedAutomation/AnointedAutomation#823, which the reviewer does not do (fixes belong to a Software
   Engineer).
2. Section 13 says `Outside audit: pending`. The owner decision of 2026-12-08 makes an outside audit report a
   condition of approval, with no open `critical` or `high` finding. No report exists yet.
3. `dotnet/AnointedAutomation.Chat.Mongo/` and `AnointedAutomation.Chat.Mongo.Tests` do not exist in this repository at
   the reviewed commit, so the third test summary required by acceptance criterion 6 cannot be pasted. Either the
   folder is added and reviewed, or the issue scope is corrected in writing.

Everything else in this review passes: the primitives match the RFC, NIST and Wycheproof corpora; the timing sweep is
clean ten times over; a 20 million call fuzz sweep found no crash, no hang and no out of memory; no third party
cryptography dependency or copied source was found; and the relay provably cannot decrypt.

Re-review on 2026-12-24: F-1 and F-2 are fixed and their issues #823 and #824 are closed, as section 15 records.
No new finding was raised. The decision is unchanged at `not approved` for one reason only: section 13 is still
pending the outside audit. The third reason in the list above is a scope question, not a defect, as section 15 records.

Result: not checked (the decision above is `not approved`; approval waits for the outside audit in section 13 only)

## 15. Update 2026-12-11: the two findings are fixed

This addendum records the follow-up to sections 6, 12 and 14. The review above is left exactly as it was recorded at
the reviewed commit (`fcd2f57`); only the status of the two findings and of the release decision changed.

| Finding | Fixed by | What changed |
| --- | --- | --- |
| F-1 | AnointedAutomation/AnointedAutomation#823, commit `681b9b8` | `MessageEnvelope.Decrypt` allocates the plaintext copy with `SecretBuffer.Allocate` and tracks whether it was handed to the caller. When the sender signature fails, the `finally` block now zeroes that copy, so no plaintext is left on the heap on the `SignatureInvalid` path. The buffer reaches the caller only after `Ed25519.VerifyStrict` returns true. The exception section 6 recorded to "every array that holds a secret is pinned and zeroed" is therefore closed. |
| F-2 | AnointedAutomation/AnointedAutomation#824, commit `10c78cb` | Every password API gained a `ReadOnlySpan<byte>` overload next to the `string` one: `Pbkdf2.DeriveSha256` and `DeriveSha512`, `BlobCrypto.Seal` and `TryOpen`, and `BackupContainer.Seal` and `TryOpen`. A caller that keeps the password in a pinned buffer never creates the `string` copy the library cannot reach. The `string` overloads stay for compatibility and keep the limitation section 6 documented. |

Release decision: still `not approved`, for one reason only.

1. Section 13 (`Outside audit: pending`) is the remaining condition. The owner decision of 2026-12-08 requires an
   outside audit report with no open `critical` or `high` finding before the first public release, and no report exists
   yet. When the auditor, the engagement date and the audited commit hashes arrive, section 13 records them and the
   decision is revisited. F-1 and F-2 no longer block approval, and section 6 no longer fails on F-1, its only
   exception.
   The third reason in section 14 (`dotnet/AnointedAutomation.Chat.Mongo/` absent) is a scope question, not a defect:
   the store implementation belongs to AnointedAutomation/AnointedAutomation-API#3856 in the hosting repository, while
   this repository owns the `IChatStore` seam and `InMemoryChatStore`, which is what section 1 reviewed.

Repeatable evidence. `.github/workflows/build-and-test.yml` now runs the cryptography tests on every pull request:

- the `test` job runs `AnointedAutomation.Cryptography.Tests` in Release, which covers the RFC, NIST and Wycheproof
  vectors, our own regression corpus and the vector coverage gate (a corpus file no test consumes fails the run);
- the same job runs the `ZeroingTests` filter again in Debug, because those tests are compiled under `#if DEBUG` and
  therefore never execute in the Release run. That is the zeroing evidence section 6 relies on.

`.github/workflows/test_cryptography_ci.py` guards both steps, so a pull request that removes them fails.

`dotnet/AnointedAutomation.Cryptography.Tests/ReleaseGateTests.cs` guards this gate itself. While this page reads
`Decision: not approved`, the package must stay `<IsPackable>false</IsPackable>` and absent from all eight publish
surfaces (`dotnet/publish-packages.sh`, `.github/workflows/nuget-publish.yml`,
`.github/workflows/version-increment.yml`, `dotnet/PUBLISHING.md`, root `README.md`, `llms.txt`, `llms.md` and
`llms.json`). Registering the package early fails the cryptography test run in `build-and-test.yml`, and flipping the
decision without registering it fails that run too, so the rule "nothing is published until this issue is approved" is
enforced by code rather than by memory.

Result: not checked (approval waits for the outside audit in section 13 only)

# AnointedAutomation.Cryptography

Jesus is King ✝️

Open source cryptography building blocks for .NET: X25519 and Ed25519, PBKDF2 and HKDF, AES-256-GCM, ChaCha20-Poly1305, group channel messages, device linking, message franking and the wire encodings around them. AES-256-GCM, PBKDF2 and HKDF wrap the base class library; X25519, Ed25519 and ChaCha20-Poly1305 are implemented in this package under security review #743, and the tests prove them against RFC, NIST and Wycheproof vectors. This package is the cryptography behind the open release gate for the chat relay and device linking.

## Status

- Not published to NuGet yet. The project sets `IsPackable=false` and its version is `1.0.0`.
- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging, and nothing else outside the base class library. A value that does not authenticate or a container that cannot be opened is logged at Warning with the exception and no key, nonce or plaintext; it is the same one fact the caller already learns from the `false` or error result.
- The security review is open: [AnointedAutomation#743](https://github.com/AnointedAutomation/AnointedAutomation/issues/743).

## Installation

Reference the project from your own project until the package is published:

```xml
<ItemGroup>
  <ProjectReference Include="..\AnointedAutomation.Cryptography\AnointedAutomation.Cryptography.csproj" />
</ItemGroup>
```

Namespace: `AnointedAutomation.Cryptography`

## Quick start

Derive a key with HKDF, seal a message with AES-256-GCM and open it again. The sizes come from the constants on the types, so the buffers are always right.

```csharp
using System;
using System.Security.Cryptography;
using AnointedAutomation.Cryptography;

byte[] ikm = RandomNumberGenerator.GetBytes(32);

Span<byte> key = stackalloc byte[AesGcm256.KeyLength];
Hkdf.DeriveSha256(ikm, ReadOnlySpan<byte>.Empty, "chat-relay-v1"u8, key);

byte[] nonce = new byte[AesGcm256.NonceLength];
RandomNumberGenerator.Fill(nonce);

byte[] plaintext = "hello from the relay"u8.ToArray();
byte[] sealedMessage = new byte[plaintext.Length + AesGcm256.TagLength];
AesGcm256.Seal(key, nonce, plaintext, ReadOnlySpan<byte>.Empty, sealedMessage);

byte[] opened = new byte[plaintext.Length];
bool authenticated = AesGcm256.TryOpen(key, nonce, sealedMessage, ReadOnlySpan<byte>.Empty, opened);

Console.WriteLine(authenticated);
```

`TryOpen` returns `true` and writes the plaintext when the tag authenticates. It returns `false` and zeroes the destination when it does not, so a changed ciphertext, nonce, tag or associated data never decodes.

## Public types

| Type | Purpose |
|---|---|
| `AesGcm256` | AES-256-GCM from NIST SP 800-38D with a 12 byte nonce and a 16 byte tag. The sealed form is the ciphertext followed by the tag. |
| `BackupContainer` | Streaming encrypted backup using the STREAM construction with AES-256-GCM, one authenticated segment at a time. |
| `BackupOpenError` | Why a backup container could not be opened. `None` is the zero value. |
| `BlobCrypto` | Seals one blob under a raw key: a random nonce, the ciphertext and the tag. |
| `RecoveryBackup` | Password protected recovery backup, with the key derived by PBKDF2-HMAC-SHA-512. |
| `ChannelCrypto` | Group channel messages: AES-256-GCM content bound to the channel, epoch, nonce, sender and message id, and a signed header. |
| `ChannelError` | Why a channel message could not be decrypted. `None` is the zero value. |
| `ChannelHeader` | The readable part of a channel message: epoch, sender and message id. |
| `ChannelKeyring` | The channel keys of every epoch this device still needs. The newest encrypts, the older ones stay readable. |
| `ChannelOpenResult` | The result of opening a channel message: an error value and, only on success, the authenticated content. |
| `ChaCha20` | The ChaCha20 stream cipher from RFC 8439 with a 96 bit nonce and a 32 bit block counter. |
| `ChaChaPolyAead` | AEAD_CHACHA20_POLY1305 from RFC 8439, binding the ciphertext to its associated data. |
| `CryptoBytes` | Shared byte helpers: hex and base64url encodings, constant-time compare, concatenation and zeroing. |
| `CryptographyInfo` | The fixed sizes this package uses across its primitives. |
| `DeviceLink` | Links a second device from an existing one through a short lived request and a six digit approval code that both devices show. |
| `DeviceProof` | Signs and verifies the proof a device presents when it registers, accepted inside a five minute window. |
| `Ed25519` | Ed25519 public keys from a seed, signatures, and strict verification. |
| `FrankedContent` | The output of `MessageFranking.Seal`: the content the sender encrypts and the commitment the sender sends to the relay. |
| `Hkdf` | HKDF with HMAC-SHA-256 from RFC 5869. |
| `IdentityKeys` | The long-term Ed25519 identity of a device: a 32 byte seed and its public key. |
| `SignedPrekey` | A signed X25519 prekey: its id, public key, the identity signature and the private key. |
| `OneTimePrekey` | A one-time X25519 prekey: its id, public key and private key. |
| `OneTimePrekeyPublic` | The public half of a one-time prekey as it appears in a key bundle. |
| `KeyBundle` | The public identity, signed prekey and one-time prekeys a device publishes. It holds no private key. |
| `KeyBundles` | Creates key bundles and verifies the identity signature on a signed prekey. |
| `IdentityVerification` | Safety numbers and contact codes for checking an identity out of band. |
| `LinkRequest` | A device link request created on the new device. Disposing it zeroes the private key. |
| `LinkRequestPublic` | The public half of a device link request. |
| `EnvelopeError` | Why an envelope could not be encrypted or decrypted. `None` is the zero value. |
| `EnvelopeException` | The exception thrown when an envelope cannot be encrypted or decrypted. Its message names only the error value. |
| `SenderIdentity` | The sender of a message: identity keys, user id and optional device id. |
| `RecipientDevice` | One recipient device: id, identity public key, signed prekey and optional one-time prekey. |
| `EncryptedEnvelope` | The result of encrypting for a set of devices: the envelope bytes and the devices that were wrapped or skipped. |
| `DecryptedEnvelope` | The result of decrypting an envelope: the authenticated sender and the content. |
| `MessageEnvelope` | Encrypts one message for a set of recipient devices and decrypts it as one of them. |
| `FrankingMetadata` | Sender and relay receive time for report verification. |
| `MessageFranking` | The franking pieces a relay uses without ever seeing a message, and the report that reveals the key. |
| `Pbkdf2` | PBKDF2 from RFC 8018 with HMAC-SHA-256 and HMAC-SHA-512. |
| `Poly1305` | The Poly1305 one-time authenticator from RFC 8439 in 26 bit limb form. |
| `ReplayLedger` | Remembers the channel messages already accepted, so the same ciphertext cannot be opened twice. |
| `VoiceKeys` | Derives the key that encrypts one voice channel in one epoch from the group channel key. |
| `WireEncoding` | Text encodings for keys and wire values: padded base64 and lower case hex, with strict decoding rules. |
| `X25519` | X25519 key pairs, a public key from a private key, and the shared secret. |

The tests in `dotnet/AnointedAutomation.Cryptography.Tests` also use a few internal helpers, such as `SecretBuffer` and the `SecretDependentAttribute` marker. Those are not part of the public surface.

## Opt-in key retention

Start one `ring.RunCleanupAsync(TimeSpan.FromHours(1), stoppingToken)` task per
long-lived ring and keep its task handle. The first check runs after one interval.
Each tick applies the same UTC policy as manual pruning. It removes keys older
than 30 days or outside the newest 20 epochs, always keeping the latest epoch.
Ensure older messages no longer need those keys before enabling cleanup.

Cancel and await the task during shutdown, handling expected cancellation.
Disposing the ring alone stops the loop on the next tick. Cleanup affects only
the in-memory ring. Hosts must separately replace persisted copies and enforce
backup retention. No timer starts automatically.

## Security notes

Only what the code and the tests show:

- Code paths that branch on secret data are marked with the internal `SecretDependentAttribute`, so a reviewer can find them.
- `SecretBuffer` hands out secret buffers and the types that hold private keys zero their memory when they are disposed.
- The tests in `dotnet/AnointedAutomation.Cryptography.Tests` cover Wycheproof vectors, RFC test vectors, fuzzed inputs and the wire encoding round trips.
- `AesGcm256.TryOpen` zeroes the destination when the tag does not authenticate, so a failed open never leaves plaintext behind.
- `WireEncoding` rejects whitespace, missing padding, non-canonical trailing bits and odd length hex instead of guessing.

## Security review

The review is tracked in [AnointedAutomation#743](https://github.com/AnointedAutomation/AnointedAutomation/issues/743). Do not treat this package as reviewed until that issue closes.

## Report verification migration

Pass the stored sender and timestamp together. The message identifier remains a separate span.
The commitment, stamp and wire format are unchanged.

```csharp
FrankingMetadata metadata = new FrankingMetadata
{
    SenderUserId = senderUserId,
    SenderDeviceId = senderDeviceId,
    ServerTimeMs = serverTimeMs
};
bool valid = MessageFranking.VerifyReport(serverKey, commitment, stamp, metadata, messageId, frankingKey, message);
```

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

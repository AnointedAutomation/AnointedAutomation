# AnointedAutomation.Voice

Jesus is King ✝️

An open source voice relay for games and chat apps: TLS over TCP (works where inbound UDP is not available), signed short-lived tokens, opaque rooms, server-driven "who may hear whom" sets, and Opus frame forwarding with bounded drop-oldest queues. The server never records, stores or logs audio; logs carry ids only.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Voice.svg)](https://www.nuget.org/packages/AnointedAutomation.Voice)

## Installation

```bash
dotnet add package AnointedAutomation.Voice
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging, AnointedAutomation.Cryptography

## How it fits together

- **Host API** (your account service) checks eligibility, membership, bans and age gates, then mints a token with `VoiceTokenIssuer` (user id, opaque room id, 5 minute maximum lifetime, HMAC-SHA256).
- **Voice client** connects with `VoiceClient.ConnectAsync`, sends Opus packets, receives `AudioOut` frames stamped with the sender id from the server.
- **Control channel**: the host API connects with `VoiceControlClient` (shared secret) and sends `SetAllowed`, `ChangeAllowed`, `Mute`, `Unmute`, `Kick`, `Invalidate` and `CloseRoom`. Each command is applied before its ack returns.
- **Authority by construction**: a frame goes only to listeners whose allowed set contains the speaker. No set means hear nothing. The client never chooses its user id, its room, mutes or who it hears.

Room ids are opaque strings of 1 to 128 characters from `[A-Za-z0-9:_-.@]`, so one server can serve several applications (for example `party:<id>`, `guild:<game>:<id>`, `prox:<server>:<scene>`, or a chat room slug).

## Wire format

Every frame is `[type: 1 byte][length: 2 bytes big endian][payload]`. See `VoiceFrameType` for the types. Audio payload is `[sequence: 4 bytes][Opus packet: 1 to 1275 bytes]`. The first frame must be `Hello` (token) or `ControlHello` (secret) within 5 seconds of connecting, including the TLS handshake.

## Encrypted media (video and screen share)

Media frames carry only ciphertext. The relay forwards them opaquely under the same authority rules as audio (allowed sets and mute), so it can never see or hear a call. Audio keeps its own wire format and rate limits; video never pushes audio out of a listener's queue.

### Wire layout

A client `Media` frame (`0x05`) payload is:

`[track 1][flags 1][frameId u32][fragmentIndex u16][fragmentCount u16][sealed fragment]`

- `track`: `1` camera video, `2` screen share.
- `flags`: bit 0 is a key frame; every other bit must be 0.
- `fragmentCount` is 1 to 64, `fragmentIndex` below it, the fragment 1 to 60000 bytes; all integers are big endian.
- The server stamps `MediaOut` (`0x85`) as `[senderIdLength 1][senderId ASCII][the client payload unchanged]`, exactly like `AudioOut`.

### Encryption

`AnointedAutomation.Voice.Media.MediaCipher` seals audio and media with AES-256-GCM under a sender key derived as
`HKDF-SHA256(ikm = voiceChannelKey, salt = empty, info = "AnointedAutomation.Voice.Media.Sender" || 0x00 || senderUserId, 32)`.

- Audio: output `[streamId u32][ciphertext][tag 16]`; nonce `[streamId][sequence][0x00000000]`; associated data is the 4 byte sequence plus `0x00`. The caller puts the sequence in front, so the relay sees `[sequence][streamId][ciphertext][tag]`.
- Media fragment: output `[streamId u32][ciphertext][tag 16]`; nonce `[streamId][frameId][fragmentIndex u16][track][0x00]`; associated data is the 10 byte media header.

Sequence and frame id start at 0 for every new `streamId`, must never repeat or go backwards, and reaching `uint.MaxValue` throws `InvalidOperationException`; the caller then starts a new epoch. `MediaCipher.NewStreamId()` gives the random 4 byte stream id; a sender uses one per connection and per epoch change.

A receiver opens audio with the voice channel key and the sender id the server stamped (`TryOpenAudio`), and assembles media with `MediaFrameAssembler`: it collects fragments per sender, track and frame id, decrypts each one as it arrives, and returns a whole frame when every fragment arrived. It keeps at most four incomplete frames per sender and track (oldest dropped) and drops an incomplete frame once a newer one completes; `KeyFrame` reports the last completed frame's key-frame bit.

### Epoch rule

When channel membership changes the host rotates the channel key. Clients derive the voice channel key for the new epoch with `VoiceKeys.DeriveVoiceChannelKey`, create a new `MediaCipher` with a new `streamId`, and stop using the old cipher at once. Ciphertext made under one epoch's key never opens under another's.

A random 32 bit `streamId` can collide between two streams of one sender on one key (about 1 in 4 billion per pair of streams). The key changes every epoch and a stream lives for one connection, so the risk is accepted.

### Media limits and metrics

Media has its own token bucket per sender, counted in payload bytes: `MediaBytesPerSecond` (default 262144, about 2 Mbit/s) with a burst of `MediaBurstBytes` (default 524288). Over the limit the frame is dropped, `VoiceMetrics.MediaFramesRateLimited` rises and the connection stays open. Each listener has a separate media queue of `MaxQueuedMediaFrames` (default 256, drop oldest). `VoiceMetrics` also exposes `MediaFramesIn`, `MediaFramesOut` and `MediaFramesDropped`.

The relay never references `MediaCipher`, `MediaFrameAssembler` or `AesGcm256`; a test scans the IL of every server-side type to prove it.

## Chat relay

`ChatRelayServer` (namespace `AnointedAutomation.Voice.Chat`) moves end-to-end encrypted envelopes between devices without decrypting them. A device authenticates with a signed token whose user id is the account and whose room id is the device id; the first `PublishBundle` of a device id pins its identity key, and a newer connection for the same device replaces the older one with `Replaced`.

**Sign in.** The host finishes OpenID Connect sign-in with `AnointedAutomation.SSO`, mints the relay token with `ChatDeviceTokens.IssueRelayToken` (300 seconds, one account `sub` and one 22 character device id from `ChatDeviceTokens.NewDeviceId`) and calls `ChatRelayServer.DisconnectAccount(sub)` on back-channel logout or account deletion, which closes every device of that account with `Invalidated` and keeps stored data. The numbered sequence is in [docs/CHAT_SIGN_IN.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/docs/CHAT_SIGN_IN.md).

## Limits (VoiceServerOptions)

Pre-auth 5 s, idle 30 s, write timeout 5 s, 64 audio frames per listener queue (drop oldest), 60 audio frames/s and 16 kB/s per sender, 256 kB/s of media per sender with a 512 kB burst and 256 media frames per listener queue, 16 connections per address, 5000 connections, 20000 rooms. Allowed sets and mutes the host API pushes belong to the room, not to a connection: a disconnect keeps them, and only Kick, Invalidate, CloseRoom or room eviction drops them. Each user's state expires 330 s after the later of their last push and last disconnect while they are not connected, and a room with no members and no state left is evicted (sweep, leave, or room cap). Audio only visits live listeners.

## Running a server

```csharp
VoiceServerOptions options = new VoiceServerOptions();
options.Port = 7000;
using VoiceServer server = new VoiceServer(options, certificate, new VoiceTokenValidator(tokenSecret), controlSecret);
server.Start();
```

Each application runs its own host using this package (the host and its deployment live outside this repository). A load and latency spike client is in [AnointedAutomation.Voice.LoadClient](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.Voice.LoadClient).

## Chat relay

The package also carries `AnointedAutomation.Voice.Chat`, an end-to-end encrypted direct-message relay for devices. It moves opaque envelopes between authenticated devices over TLS on TCP using the same frame header as the voice relay. The relay verifies published identities with `Ed25519.VerifyStrict`, stamps every accepted message for abuse reporting and stores it until delivery; it never holds a message key, parses an envelope or decrypts anything.

```csharp
ChatRelayOptions options = new ChatRelayOptions();
options.Port = 7000;
options.FrankingServerKey = frankingServerKey; // 32 bytes from configuration
using ChatRelayServer relay = new ChatRelayServer(options, certificate, new VoiceTokenValidator(tokenSecret), new InMemoryChatStore(options));
relay.Start();
```

Tokens come from `VoiceTokenIssuer`: the user id is the account id and the room id is the device id. A second socket for the same `(userId, deviceId)` closes the first with `VoiceCloseReason.Replaced`.

### Chat frame types

| Value | Frame | Direction | Payload |
|---|---|---|---|
| 0x21 | `Hello` | client to server | token in ASCII (at most 1024 bytes) |
| 0x22 | `PublishBundle` | client to server | `[identityKey 32][registrationId u32][signedPrekeyId u32][signedPrekey 32][signedPrekeySig 64][otpCount u16][otpCount x ([otpId u32][otpPub 32])]` |
| 0x23 | `FetchBundle` | client to server | `[userId str]` |
| 0x24 | `Send` | client to server | `[messageId 16][commitment 32][recipientCount u8][recipientCount x deviceId str][envelope: remaining]` |
| 0x25 | `Ack` | client to server | `[messageId 16]` |
| 0x26 | `Ping` | client to server | up to 16 bytes |
| 0x27 | `Report` | client to server | `[messageId 16][senderUserId str][senderDeviceId str][serverTimeMs i64][commitment 32][stamp 32][frankingKey 32][message: remaining]` |
| 0xA1 | `HelloOk` | server to client | `[status 1 = Ok]` |
| 0xA2 | `BundleResult` | server to client | `[status][deviceCount u16][deviceCount x ([deviceId str][identityKey 32][registrationId u32][signedPrekeyId u32][signedPrekey 32][signedPrekeySig 64][hasOtp 1][if hasOtp: otpId u32, otpPub 32])]` |
| 0xA3 | `SendResult` | server to client | `[messageId 16][status]` |
| 0xA4 | `Deliver` | server to client | `[messageId 16][senderUserId str][senderDeviceId str][serverTimeMs i64][commitment 32][stamp 32][envelope: remaining]` |
| 0xA5 | `Closing` | server to client | `[VoiceCloseReason 1]` |
| 0xA6 | `Pong` | server to client | same bytes as the `Ping` |
| 0xA7 | `ReportResult` | server to client | `[messageId 16][status]` |

`str` is a 1 byte length then that many ASCII bytes, valid per `VoiceProtocol.IsValidId`. Integers are big endian. `ChatStatus`: `Unknown 0`, `Ok 1`, `Malformed 2`, `BadSignature 3`, `IdentityMismatch 4`, `UnknownRecipient 5`, `TooManyRecipients 6`, `TooLarge 7`, `QueueFull 8`, `RateLimited 9`, `InvalidReport 10`.

The relay never references `AesGcm256`, `X25519`, `MessageEnvelope`, `ChannelCrypto` or `BackupContainer`; from Cryptography it calls only `Ed25519.VerifyStrict` and `MessageFranking`. Envelope bytes are stored and forwarded unchanged.

### Behaviour and defaults

`ChatRelayOptions.Validate()` requires `Port` and a 32 byte `FrankingServerKey`. Defaults: pre-auth 5 s, idle 60 s, write 5 s, 5000 connections, 16 per address, 16 recipients, 60000 byte envelope, 1000 queued per device, 7 day queue lifetime, 16 devices per user, 100 one-time prekeys per bundle, 5 sends/s with a burst of 20, 60000 byte report message and 20 reports per user per hour.

- The first frame must be `Hello`; nothing else is accepted before it, and `PreAuthTimeout` closes the connection with `AuthTimeout`.
- A bundle's signed prekey must verify against its identity key, the first publish fixes the device identity, and a user's seventeenth device is refused.
- Fetches claim one one-time prekey per device; a claimed prekey is never returned twice.
- A send is checked for recipient count, envelope size, known devices and rate before anything is queued, so a rejected send delivers to nobody.
- An accepted send is stored for each recipient and delivered immediately when the device is connected. Undelivered messages are sent in queue order right after `HelloOk` on reconnection and stay until the recipient sends `Ack`.
- `MessageFranking.ServerStamp` stamps the sender commitment with the authenticated sender ids, message id and relay time. A `Report` is stored only when `MessageFranking.VerifyReport` matches the commitment, stamp and all metadata; reports are otherwise rejected and per-user reports are rate limited.
- Each connection has a bounded outbound queue (drop oldest), so one slow reader never blocks a sender. A write that misses `WriteTimeout` closes only that connection.

### What the relay can see

Envelopes are opaque, but the relay necessarily sees metadata: the authenticated sender, the recipient device ids, message sizes, send times and how often a device sends. It stores the sender commitment and its own stamp with each queued message, and a report releases the message and franking key to the owner. Treat the metadata as visible to the hosting operator and keep the message bodies encrypted end to end.

### Chat client

`ChatClient` speaks the relay protocol for apps. It carries sealed envelopes only: it never decrypts and never logs message bytes, keys or tokens.

```csharp
await using ChatClient client = new ChatClient("chat.example.org", 7443, null, TimeSpan.FromSeconds(10));
client.MessageDelivered += (sender, args) => store.Save(args.Message);
client.Disconnected += (sender, args) => ScheduleReconnect(args.Reason);
await client.ConnectAsync(relayToken, cancellationToken);
ChatStatus published = await client.PublishBundleAsync(bundle, cancellationToken);
ChatFetchResult peer = await client.FetchBundleAsync("bob", cancellationToken);
ChatStatus sent = await client.SendAsync(messageId, commitment, new[] { "device-b" }, envelope, cancellationToken);
await client.AckAsync(deliveredMessageId, cancellationToken);
```

- Subscribe to `MessageDelivered` before `ConnectAsync`: queued messages arrive right after `HelloOk`. Handlers run on the read loop, so keep them short.
- The third constructor argument is the certificate check, for pinning or tests; null uses the system trust store. The check is never skipped, and a refused certificate throws `AuthenticationException`.
- Every call takes a `CancellationToken` and has the request timeout (`TimeoutException`). A refused token throws `ChatClientException` with `Reason == VoiceCloseReason.AuthFailed`.
- A lost or closed connection ends every waiting call with `ChatClientException` and raises `Disconnected` once. There is no automatic reconnect: create a new client.
- `PingAsync` waits for the matching pong; `ReportAsync` reports a delivered message with its franking key and disclosed bytes.

## Nullable reference types (0.2.0)

Compiled with nullable reference types enabled (nullable was disabled before). Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. The full list is in [CHANGELOG.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Voice/CHANGELOG.md).

- `VoiceRegistry.FindRoom`, `GetOrCreateRoom` and `Admit` return `VoiceRoom?`; `VoiceTokenValidator.Validate` and `VoiceControlCodec.TryDecode` return nullable `out` values.
- `VoiceReceivedFrame.SenderId` is `string?` (set for audio frames only).
- `VoiceServer.LocalPort` and `StopAsync` throw `InvalidOperationException` before `Start`.

## License

MIT. No third-party code is included.

# AnointedAutomation.Voice

Jesus is King ✝️

An open source voice relay for games and chat apps: TLS over TCP (works where inbound UDP is not available, such as Railway), signed short-lived tokens, opaque rooms, server-driven "who may hear whom" sets, and Opus frame forwarding with bounded drop-oldest queues. The server never records, stores or logs audio; logs carry ids only.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Voice.svg)](https://www.nuget.org/packages/AnointedAutomation.Voice)

## Installation

```bash
dotnet add package AnointedAutomation.Voice
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Logging

## How it fits together

- **Host API** (your account service) checks eligibility, membership, bans and age gates, then mints a token with `VoiceTokenIssuer` (user id, opaque room id, 5 minute maximum lifetime, HMAC-SHA256).
- **Voice client** connects with `VoiceClient.ConnectAsync`, sends Opus packets, receives `AudioOut` frames stamped with the sender id from the server.
- **Control channel**: the host API connects with `VoiceControlClient` (shared secret) and sends `SetAllowed`, `ChangeAllowed`, `Mute`, `Unmute`, `Kick`, `Invalidate` and `CloseRoom`. Each command is applied before its ack returns.
- **Authority by construction**: a frame goes only to listeners whose allowed set contains the speaker. No set means hear nothing. The client never chooses its user id, its room, mutes or who it hears.

Room ids are opaque strings of 1 to 128 characters from `[A-Za-z0-9:_-.@]`, so one server can serve several products (for example `party:<id>`, `guild:<game>:<id>`, `prox:<server>:<scene>`, or a chat room slug).

## Chat relay

`ChatRelayServer` and `ChatDeviceTokens` (namespace `AnointedAutomation.Voice.Chat`) tie a chat device to an Anointed Automation account. The relay accepts only a short-lived signed token minted by the host for one account (`sub`) and one device id; the first `PublishBundle` of a device id pins its identity key, a newer connection for the same device replaces the older one with `Replaced`, and `DisconnectAccount` closes every device of an account on logout. Identity keys are generated on the device and never leave it.

**Sign in.** The host finishes OpenID Connect sign-in with `AnointedAutomation.SSO`, mints the relay token with `ChatDeviceTokens.IssueRelayToken` (300 seconds, one account and one device) and calls `ChatRelayServer.DisconnectAccount` on back-channel logout or account deletion. The numbered sequence, from sign in to the first relay frame, is in [docs/CHAT_SIGN_IN.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/docs/CHAT_SIGN_IN.md).

## Wire format

Every frame is `[type: 1 byte][length: 2 bytes big endian][payload]`. See `VoiceFrameType` for the types. Audio payload is `[sequence: 4 bytes][Opus packet: 1 to 1275 bytes]`. The first frame must be `Hello` (token) or `ControlHello` (secret) within 5 seconds of connecting, including the TLS handshake.

## Limits (VoiceServerOptions)

Pre-auth 5 s, idle 30 s, write timeout 5 s, 64 frames per listener queue (drop oldest), 60 frames/s and 16 kB/s per sender, 16 connections per address, 5000 connections, 20000 rooms. Allowed sets and mutes the host API pushes belong to the room, not to a connection: a disconnect keeps them, and only Kick, Invalidate, CloseRoom or room eviction drops them. Each user's state expires 330 s after the later of their last push and last disconnect while they are not connected, and a room with no members and no state left is evicted (sweep, leave, or room cap). Audio only visits live listeners.

## Running a server

```csharp
VoiceServerOptions options = new VoiceServerOptions();
options.Port = 7000;
using VoiceServer server = new VoiceServer(options, certificate, new VoiceTokenValidator(tokenSecret), controlSecret);
server.Start();
```

Each product runs its own host using this package (the host and its deployment live outside this repository). A load and latency spike client is in [AnointedAutomation.Voice.LoadClient](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.Voice.LoadClient).

## Nullable reference types (0.2.0)

Compiled with nullable reference types enabled (nullable was disabled before). Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. The full list is in [CHANGELOG.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Voice/CHANGELOG.md).

- `VoiceRegistry.FindRoom`, `GetOrCreateRoom` and `Admit` return `VoiceRoom?`; `VoiceTokenValidator.Validate` and `VoiceControlCodec.TryDecode` return nullable `out` values.
- `VoiceReceivedFrame.SenderId` is `string?` (set for audio frames only).
- `VoiceServer.LocalPort` and `StopAsync` throw `InvalidOperationException` before `Start`.

## License

MIT. No third-party code is included.

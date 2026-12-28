# Changelog: AnointedAutomation.Voice

## 1.2.0 (unreleased)

Restore saved chat reports. Additive.

- `ChatReport.Restore(id, reporterUserId, origin, commitment, stamp, frankingKey, message, createdUtc, state)` and the short form `ChatReport.Restore(id, content, createdUtc, state)`: an `IChatStore` outside the package rebuilds a saved report with its id, creation time and state. Lengths are checked (message id 16, commitment, stamp and franking key 32 bytes), the id must not be blank, `createdUtc` must have offset zero and `state` must be defined. Arrays are copied. The setters stay internal.
- `ChatReportSummary(ChatReport)` is now public, so such a store can answer `ListReportsAsync`.

## 1.1.0 (unreleased)

Chat client. Additive.

- `ChatClient`: connects to `ChatRelayServer` over TLS and sends Hello, PublishBundle, FetchBundle, Send, Ack, Ping and Report, with the `MessageDelivered` and `Disconnected` events. Every call takes a `CancellationToken` and has a timeout; a lost connection ends every waiting call with `ChatClientException` and raises `Disconnected` once. No automatic reconnect. The certificate check is passed in and never skipped.
- New public types: `ChatClientException`, `ChatDeliveredEventArgs`, `ChatDisconnectedEventArgs`, `ChatFetchResult`. `ChatCodec` stays internal.

## 1.0.0 (unreleased)

Breaking API changes require recompilation. The serialized fields and chat frame layout are unchanged.

- In `TryOpenMediaFragment`, group the five header arguments into `new MediaFragmentHeader(track, flags, frameId, fragmentIndex, fragmentCount)`.
- In `ChatDeviceBundle`, replace the three consecutive signed prekey arguments with `new ChatSignedPrekey(signedPrekeyId, signedPrekey, signedPrekeySignature)`.
- In `ChatReport`, keep the reporter first and pass `new ChatMessageOrigin(senderUserId, senderDeviceId, messageId, serverTimeMs)` next. Keep the remaining four arguments in order.
- Both input structs hold references until the receiving constructor copies the byte arrays. Construct them at the call site.

Chat sign-in with Anointed Automation accounts. Additive.

- `ChatDeviceTokens`: `NewDeviceId()` (22 character base64url id from 16 random bytes), `IsValidDeviceId` and `IssueRelayToken`, a 300 second relay token for one account subject and one device id.
- `ChatRelayServer.DisconnectAccount(accountSubject)`: closes every connection of one account with `Invalidated` and returns how many it closed; stored data is kept.
- `docs/CHAT_SIGN_IN.md`: the sign-in sequence from OpenID Connect to the first relay frame.

End-to-end encrypted call media: audio, video and screen share now travel as ciphertext, and the relay forwards video and screen share as opaque, fragmented media frames. Media keys are derived from the voice channel key, so the relay cannot hear or see a call.

- `VoiceFrameType.Media` (0x05, client to server) and `VoiceFrameType.MediaOut` (0x85, server to listeners), with the payload `[track][flags][frameId u32][fragmentIndex u16][fragmentCount u16][sealed fragment]` and the server-stamped sender id, as for audio.
- `VoiceProtocol.MediaHeaderSize`, `MaxMediaFragmentBytes`, `MaxMediaFragments`, `MaxMediaPayload`, `MaxMediaOutPayload`, `MediaTrackCamera`, `MediaTrackScreen`, `MediaFlagKeyFrame`, `IsValidMediaPayload`, `BuildMediaOut` and `TryParseMediaOut`.
- `VoiceServerOptions.MediaBytesPerSecond` (262144), `MediaBurstBytes` (524288) and `MaxQueuedMediaFrames` (256), validated by `Validate()`; media has its own token bucket per sender and its own bounded queue per listener, so video never evicts audio.
- `VoiceMetrics.MediaFramesIn`, `MediaFramesOut`, `MediaFramesDropped` and `MediaFramesRateLimited`; over the media limit the frame is dropped and the connection stays open, and a muted sender's media reaches nobody.
- `VoiceClient.SendMediaAsync`, and `VoiceReceivedFrame.MediaOffset`/`MediaLength` for `MediaOut` frames (0 for every other type).
- `IVoiceConnection.EnqueueMedia` and `VoiceRoom.ForwardMedia`: the interface gained a member, so other implementations must add it.
- `AnointedAutomation.Voice.Media.MediaCipher`: AES-256-GCM audio and fragment sealing with a sender key derived from the voice channel key, unique nonces per stream, and `NewStreamId()`; `AnointedAutomation.Voice.Media.MediaFrameAssembler` reassembles and decrypts fragments, keeping at most four incomplete frames per sender and track.
- Tests: media protocol validation, cipher round trips and nonce uniqueness, out-of-order and dropped fragments, the epoch separation, relay authority, mute, rate limiting, queue isolation, and an IL guard proving the server-side types reference no media crypto. The chat relay's decryption guard now scans the chat relay types' IL, because the client-side `MediaCipher` in the same assembly legitimately calls `AesGcm256`.

End-to-end encrypted direct-message relay in `AnointedAutomation.Voice.Chat`. Envelopes stay opaque: the relay verifies device identities, fans out ciphertext, queues it for offline devices and stamps it for abuse reports. No version bump; the release that publishes this also publishes AnointedAutomation.Cryptography, which Voice now references.

- `ChatRelayServer`: TLS over TCP listener with token authentication (the token room id is the device id), `Hello`/`HelloOk`, `PublishBundle`, `FetchBundle`, `Send`, `Ack`, `Ping` and `Report`.
- `ChatCodec` wire layouts for bundles, sends, deliveries, acknowledgements and reports.
- `ChatRelayOptions`, `ChatRelayOptions.Validate()` and `ChatMetrics`.
- `IChatStore` and `InMemoryChatStore` for bundles, per-device offline queues and the abuse report queue.
- `ChatBundle`, `ChatDeviceBundle`, `ChatQueuedMessage`, `ChatReport`, `ChatReportSummary`, `ChatReportState`, `ChatFrameType` and `ChatStatus`.
- Franking through `MessageFranking.Seal`, `MessageFranking.ServerStamp` and `MessageFranking.VerifyReport`; the relay calls no decryption API.
- Tests: integration, codec, store, options, a decryption-reference guard and a tagged load test (200 devices, 10,000 envelopes).

## 0.2.3

Additive metrics for the host's `/metrics` endpoint. Counters only, still no ids, tokens or audio in any metric.

- `VoiceMetrics.BytesOut`: total bytes written to client and control sockets since start, framing included (the counterpart of `BytesIn`). Counted at the write path: the coalesced listener flush, the closing frame, the `HelloOk` handshake frame and each control `ack`.
- `VoiceMetrics.RoomsActive`: rooms held by the registry now. Rises when a new room is inserted and falls once per room actually removed (leave, sweep, `CloseRoom`, `CloseAll`).
- `VoiceMetrics.PlayersActive`: connected members across all rooms now. Follows `Admit` and `Remove`, and the drop paths that do not go through `Remove` (`Kick`, `Invalidate`, `CloseRoom`, `CloseAll`, eviction); a replaced connection is one member out and one in, so the gauge does not move.

## 0.2.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Protocol and relay behaviour are unchanged.

- `VoiceReceivedFrame.SenderId` is `string?`: it is set for `AudioOut` frames only.
- `VoiceRegistry.FindRoom`, `GetOrCreateRoom` (null at the room cap) and `Admit` (null when rejected) return `VoiceRoom?`. `VoiceRoom.Attach` returns the replaced connection as `out IVoiceConnection?` and `VoiceRoom.Revoke` returns `IVoiceConnection?`.
- `VoiceTokenValidator.Validate` takes `string? token` and returns `out VoiceToken?` (null unless the result is `None`). `VoiceControlCodec.TryDecode` and `BoundedFrameQueue.TryDequeue` carry `[NotNullWhen(true)]` on their nullable `out` values. `VoiceProtocol.IsValidId` takes `string?` (null is not a valid id).
- `VoiceControlCommand`'s constructor and `ChangeAllowed` take `IReadOnlyList<string>?` for `add` and `remove` (null means none).
- The `certificateValidation` argument of `VoiceClient.ConnectAsync`, `VoiceControlClient.ConnectAsync` and `VoiceClient.DefaultTlsOptions` is nullable (null uses the system trust store, as documented before).
- `VoiceServer.LocalPort` and `VoiceServer.StopAsync` throw `InvalidOperationException` when the server was not started (they threw a null reference before).
- A queued frame ring that holds a null slot below its count throws `InvalidOperationException` instead of returning a null frame.

The nine public fields on `VoiceReceivedFrame` are now read/write properties. Recompile callers and replace direct field reflection or ref arguments with property access. Relay error boundaries use the shared recovery policy and propagate process-fatal exceptions.

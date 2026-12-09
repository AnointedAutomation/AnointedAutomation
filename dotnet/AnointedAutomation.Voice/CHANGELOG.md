# Changelog: AnointedAutomation.Voice

## Unreleased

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

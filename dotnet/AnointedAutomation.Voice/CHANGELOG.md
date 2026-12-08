# Changelog: AnointedAutomation.Voice

## Unreleased

Chat device sign-in helpers in the new `AnointedAutomation.Voice.Chat` namespace. Additive: no existing type changes.

- `ChatDeviceTokens`: 22 character random device ids and 300 second relay tokens bound to one account subject and one device id.
- `ChatRelayServer`: TLS listener that accepts only those tokens, and only when the token's room id is a device id (a voice room token signed with the same secret is refused with `AuthFailed`), pins a device's identity key on its first `PublishBundle`, replaces an older connection of the same device with `Replaced`, and `DisconnectAccount` closes every device of one account with `Invalidated`.
- `ChatRelayOptions`, `ChatMetrics`, `ChatFrameType` and `ChatStatus` for the relay's limits, counters and frames.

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

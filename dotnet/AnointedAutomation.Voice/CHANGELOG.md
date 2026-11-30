# Changelog: AnointedAutomation.Voice

## 0.2.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Protocol and relay behaviour are unchanged.

- `VoiceReceivedFrame.SenderId` is `string?`: it is set for `AudioOut` frames only.
- `VoiceRegistry.FindRoom`, `GetOrCreateRoom` (null at the room cap) and `Admit` (null when rejected) return `VoiceRoom?`. `VoiceRoom.Attach` returns the replaced connection as `out IVoiceConnection?` and `VoiceRoom.Revoke` returns `IVoiceConnection?`.
- `VoiceTokenValidator.Validate` takes `string? token` and returns `out VoiceToken?` (null unless the result is `None`). `VoiceControlCodec.TryDecode` and `BoundedFrameQueue.TryDequeue` carry `[NotNullWhen(true)]` on their nullable `out` values. `VoiceProtocol.IsValidId` takes `string?` (null is not a valid id).
- `VoiceControlCommand`'s constructor and `ChangeAllowed` take `IReadOnlyList<string>?` for `add` and `remove` (null means none).
- The `certificateValidation` argument of `VoiceClient.ConnectAsync`, `VoiceControlClient.ConnectAsync` and `VoiceClient.DefaultTlsOptions` is nullable (null uses the system trust store, as documented before).
- `VoiceServer.LocalPort` and `VoiceServer.StopAsync` throw `InvalidOperationException` when the server was not started (they threw a null reference before).
- A queued frame ring that holds a null slot below its count throws `InvalidOperationException` instead of returning a null frame.

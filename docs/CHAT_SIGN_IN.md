# Chat: sign in with Anointed accounts

Jesus is King ✝️

Anointed Chat ties every device to an Anointed Automation account with the same OpenID Connect provider every
other Anointed Automation product uses, so there is no second password. After sign in, the host server mints a
short-lived relay token for one account and one device; the chat relay accepts only such tokens, and a logout
disconnects that account's devices. Identity keys are generated on the device and never leave it.

The public package supplies the helpers. The host application (the private hosting repository) owns the web
server, the sign-in routes, the token route and the user database.

## The sequence, from sign in to the first relay frame

1. **Sign in.** The app opens the host's sign-in route. The host runs authorization code with PKCE S256 through
   `AnointedAutomation.SSO` and, after the callback, reads the account's stable id from `User.GetAnointedSubject()`
   (the `sub` claim). The issuer and the endpoints come from the host's configuration and the discovery document,
   never from a constant in the app. See [Sign in with Anointed Automation](./SIGN_IN_WITH_ANOINTED_AUTOMATION.md).
2. **Prepare the device, once.** On first start the app makes a 22 character random device id, the same shape as
   `ChatDeviceTokens.NewDeviceId()`, and generates its identity keys locally with `IdentityKeys`. The private keys
   stay on the device; only the public identity key is ever published.
3. **Ask the host for a relay token.** The app calls the host's token route (defined by the host, authenticated by
   the app's own session) with its device id. The host calls
   `ChatDeviceTokens.IssueRelayToken(issuer, sub, deviceId, DateTimeOffset.UtcNow)` with the relay secret from
   configuration and returns the token. The host mints a token only for an account that may chat.
4. **Connect to the relay.** The app opens TLS to the relay, sends `Hello` with the token, waits for `HelloOk`,
   then sends `PublishBundle` with its identity key. The relay pins the first identity key of a device id, so a
   later bundle with another key is answered with `IdentityMismatch`.
5. **Refresh before every reconnect.** A relay token lives 300 seconds, the voice token cap. The app asks the
   token route again before each connection and never reuses an expired token; the relay refuses one with
   `AuthFailed`.
6. **Log out.** On back-channel logout or account deletion the host calls `ChatRelayServer.DisconnectAccount(sub)`.
   The relay closes every device of that account with `Invalidated`, and the host stops minting tokens for it. The
   back-channel logout token is validated for the host by `MapAnointedBackchannelLogout` (section 6 of the sign-in
   guide).

## What the host must do

- Run the standard sign-in flow and keep the client secret on the server, never in the app.
- Expose the sign-in route and a token route that is authenticated by the app's session.
- Key your users on `sub`. Never link accounts on an unverified email.
- Map a subject that the relay id rule cannot carry before calling `IssueRelayToken`; the call throws instead of
  minting a token the relay would refuse.
- Share the relay token secret only between the host and the relay, from configuration.
- On back-channel logout, account deletion or a ban, call `DisconnectAccount(sub)` and refuse new tokens for that
  account.
- Keep device removal and the device list in the host (the app shows them; the relay does not).

## What the app must do

- Keep the device id and the identity keys in device-protected storage. The private keys never go to the host or
  the relay.
- Request a fresh relay token before every connection, not once at sign in.
- Treat `IdentityMismatch` as a fatal device error: another identity key is using this device id.
- On logout, close the connection and delete the local session.

## Limits

| Item | Rule |
|---|---|
| Device id | 22 characters from `A-Z a-z 0-9 - _` (unpadded base64url) |
| Account subject | 1 to 128 characters from `A-Z a-z 0-9 : _ - . @`; anything else makes `IssueRelayToken` throw |
| Relay token | 300 seconds; the relay refuses an expired token, or one whose room id is not a device id |
| Token audience | One account and one device; the relay reads them from the token, never from the client |

The relay sees account ids, device ids, connection times and an identity key. It never sees a private key, a
token after authentication, or message content.

## See also

- [Sign in with Anointed Automation](./SIGN_IN_WITH_ANOINTED_AUTOMATION.md)
- [AnointedAutomation.SSO](../dotnet/AnointedAutomation.SSO/README.md)
- [AnointedAutomation.Voice README](../dotnet/AnointedAutomation.Voice/README.md)

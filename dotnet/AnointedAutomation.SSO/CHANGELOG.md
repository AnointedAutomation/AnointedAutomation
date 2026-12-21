# Changelog: AnointedAutomation.SSO

## 4.0.0

BackchannelLogoutEvent now use read-only fields backed by invariant resources. Values are unchanged. Recompile and replace constant-only uses with runtime comparisons.

## 3.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Validation behavior (Logout Token rules, replay protection, verified email, session status) is unchanged.

- `AnointedAutomationOptions.ClientId` and `ClientSecret` are `string?` (null means not set; `Validate()` still rejects a missing value). `AnointedAutomationOptions.Events` and `ConfigureOpenIdConnect` are nullable.
- `AnointedLogout.Jti` is now `required`: every `new AnointedLogout { ... }` must set it. `AnointedLogout.Sub` and `AnointedLogout.Sid` are `string?` (a logout names a sub, a sid, or both).
- `AnointedLogoutValidationOptions.Issuer` and `ClientId` are `string?` (`Validate()` still rejects a missing value).
- `AnointedLogoutValidationResult.Logout` and `Error` are nullable. `IsValid` carries `[MemberNotNullWhen]`, so after `if (result.IsValid)` the compiler treats `Logout` as non-null, and after `if (!result.IsValid)` it treats `Error` as non-null.
- `AnointedLogoutTokenValidator.ValidateAsync` takes `string? logoutToken` (a null or blank token still returns a failed result).
- `GetAnointedSessionId` and `GetAnointedEmail` return `string?` (null when the claim is absent). `GetAnointedSubject` still returns `string` and throws when there is no `sub`.
- `AnointedSessionCheck.Reason` and `Error` are `string?`, and `AnointedSessionCheck.Active` and `Ended` take `string? reason`.
- `AnointedSessionStatusOptions.ApiKey` and `AppName` are `string?` (`Validate()` still rejects a missing value).

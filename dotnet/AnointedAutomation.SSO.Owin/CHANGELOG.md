# Changelog: AnointedAutomation.SSO.Owin

## 4.0.0

BackchannelLogoutEvent, LogoUrl now use read-only fields backed by invariant resources. Values are unchanged. Recompile and replace constant-only uses with runtime comparisons.

## 3.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Validation behavior (Logout Token rules, replay protection, verified email, session status) is unchanged.

The package targets net472, which has no `System.Diagnostics.CodeAnalysis` nullable attributes (`MemberNotNullWhen`, `NotNullWhen`) and no `required` members, and this package adds no polyfills for them. So the compiler cannot be told that `IsValid` implies `Logout` is set; check the nullable member itself.

- `AnointedAutomationOptions.ClientId`, `ClientSecret`, `RedirectUri` and `SignInAsAuthenticationType` are `string?` (null means not set; `Validate()` still rejects a missing required value). `Notifications`, `ConfigureOpenIdConnect` and `BackchannelHttpClient` are nullable.
- `AnointedLogout` has no parameterless constructor: `new AnointedLogout(jti)`, and `Jti` is get-only. `Sub` and `Sid` are `string?` (a logout names a sub, a sid, or both).
- `AnointedLogoutValidationOptions.Issuer` and `ClientId` are `string?` (`Validate()` still rejects a missing value).
- `AnointedLogoutValidationResult.Logout` and `Error` are nullable. `IsValid` is now `Logout != null`; after `if (result.Logout != null)` the compiler treats the logout as set.
- `AnointedLogoutTokenValidator.ValidateAsync` takes `string? logoutToken` (a null or blank token still returns a failed result).
- `GetAnointedSessionId` and `GetAnointedEmail` return `string?` (null when the claim is absent). `GetAnointedSubject` still returns `string` and throws when there is no `sub`.
- `AnointedSessionCheck.Reason` and `Error` are `string?`, and `AnointedSessionCheck.Active` and `Ended` take `string? reason`.
- `AnointedSessionStatusOptions.ApiKey` and `AppName` are `string?` (`Validate()` still rejects a missing value).
- `AnointedSignInButtonOptions.StartUrl`, `ReturnTo` and `CssClass`, the same properties on the Web Forms `AnointedSignInButton` control, and the `returnTo` argument of the `Html.AnointedSignInButton` overload are nullable.

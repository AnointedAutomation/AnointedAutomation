# Changelog: AnointedAutomation.SSO.UI

## 3.0.0

LogoUrl now use read-only fields backed by invariant resources. Values are unchanged. Recompile and replace constant-only uses with runtime comparisons.

## 2.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Requires AnointedAutomation.SSO 3.0.0.

- `AnointedUserInfo.Sub`, `Email`, `Name`, `PreferredUsername` and `Picture` are `string?`.
- `AnointedReturnTo.SafeRelativePath` takes and returns `string?` (null when the value is not a safe same-site path).
- `AnointedButtonLook.RequireStartUrl` and `BuildStartUrl` take `string?` arguments and still throw `InvalidOperationException` for a missing start URL or return-to parameter name.
- `AnointedSignInTagHelper.StartUrl` and `ReturnTo`, and `AnointedSignOutTagHelper.Action`, `ReturnTo` and `ViewContext` are nullable (a missing `start-url` or `action` still throws `InvalidOperationException`).
- The Blazor parameters `AnointedSignInButton.StartUrl`, `ReturnTo`, `Class` and `AdditionalAttributes`, and `AnointedSignOutButton.Action`, `ReturnTo`, `Class` and `AdditionalAttributes` are nullable.
- `MapAnointedAutomationAuth(prefix, configure)` takes a nullable `configure`.
- The sign-out route now throws `InvalidOperationException` with a clear message when the challenge scheme's OpenID Connect options have neither a loaded configuration nor a `ConfigurationManager` (it threw `NullReferenceException` before).
- `<anointed-sign-out>` now throws `InvalidOperationException` with a clear message when the antiforgery service returns no request token (it rendered an empty token field before).

# Changelog: AnointedAutomation.Templates

## 1.1.0

New apps generated from `anointed-razor` and `anointed-blazor` start with nullable reference types enabled (`<Nullable>enable</Nullable>`, it was `disable`), the generated `Program.cs` reads the required configuration values as `string?`, and the Razor Pages template checks `User.Identity` for null before reading `IsAuthenticated`. Apps that were already generated are not touched. If you want the old behaviour in a new app, set `<Nullable>disable</Nullable>` in its project file.

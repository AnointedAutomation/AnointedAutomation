# Changelog: AnointedAutomation.Templates

## 1.1.0

Versions 1.0.0 to 1.0.2 installed no templates: the `.template.config/template.json` files were never committed (a `.gitignore` rule hid them), so `dotnet new install` listed nothing. 1.1.0 is the first version where `dotnet new install` lists `anointed-razor` and `anointed-blazor`, and its post-action now prints the user-secrets commands for the client id and secret.

New apps generated from `anointed-razor` and `anointed-blazor` start with nullable reference types enabled (`<Nullable>enable</Nullable>`, it was `disable`), the generated `Program.cs` reads the required configuration values as `string?`, and the Razor Pages template checks `User.Identity` for null before reading `IsAuthenticated`. Apps that were already generated are not touched. If you want the old behaviour in a new app, set `<Nullable>disable</Nullable>` in its project file.

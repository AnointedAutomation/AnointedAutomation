# AnointedAutomation (open source libraries)

## What this is
MIT licensed libraries from Anointed Automation: .NET 10 NuGet packages (`dotnet/`, plus the net472
`AnointedAutomation.SSO.Owin` and the `dotnet/templates/AnointedAutomation.Templates` pack), the
`@anointedautomation/sso*` npm packages (`js/`), the Python kit (`python/anointed-sso/`), the PHP kit
(`php/anointed-sso/`) and the AnointedSSO Swift package (`swift/`, `Package.swift` at root).
Org: AnointedAutomation on GitHub. Umbrella site: anointed.company.

## Inputs
- `PROJECT_WORK.md` (active tasks, gitignored; history in `docs/archive/PROJECT_WORK_HISTORY.md`, do not auto-read).
- GitHub issues and Dependabot PRs. Partner/portal docs: `docs/`.

## Process
- .NET (run from `dotnet/`): `dotnet restore`, `dotnet build --configuration Release`,
  `dotnet test <Project>.Tests/<Project>.Tests.csproj --configuration Release` (solution: `dotnet/AnointedAutomation.sln`).
- JS (every `js/*` package: sso, -react, -next, -vue, -nuxt, -angular, -sveltekit, -react-native): `npm test`
  (runs `node --test test/*.test.js`; pretest installs or links what it needs).
- Python (`python/anointed-sso/`): venv (`.venv`, gitignored), `pip install -e ".[test]"`, `python -m pytest`.
- PHP (`php/anointed-sso/`): `composer install && vendor/bin/phpunit`. The root `composer.json` is the Packagist manifest
  (no split repo); keep it in step with `php/anointed-sso/composer.json` (CI checks), and `composer validate --strict` it.
- Swift (repo root): `swift test`.
- Android (`android/AnointedSSO/`): `gradle :anointedsso:testDebugUnitTest`.
- Every source file starts with the Anointed copyright header and ends it with "Jesus is King" (see `CONTRIBUTING.md`).
- New code needs unit tests. Test projects sit next to each package as `<Package>.Tests`.

## Outputs
- Work on `develop`, PR to `master`. Version-increment workflow bumps patch versions on the PR.
- Push to `master` runs `nuget-publish.yml` (NuGet Trusted Publishing, OIDC, no stored key). Unchanged packages are skipped.
- npm publish: `npm-publish.yml`. Swift: released by semver tag (`swift-sso-release.yml`).
- PHP: Packagist reads versions from the repo git tags. Swift also uses plain semver tags at the repo root, so there is ONE
  tag stream: cutting a Swift tag also publishes that number as a PHP version, and a PHP release is a tag. Plan tags
  with both kits in mind. Details: `dotnet/PUBLISHING.md` ("Publishing PHP").

## Verification
- `cd dotnet && dotnet build --configuration Release && dotnet test --configuration Release`
- `cd js/anointed-sso && npm test`; `swift test`.
- CI: `.github/workflows/build-and-test.yml`, `js-anointed-sso.yml`, `swift-anointed-sso.yml`, `codeql-analysis.yml`.
- Runner images are pinned (`ubuntu-24.04`, `windows-2025`, `macos-15`); bump them deliberately in one reviewed change.

## Read only when needed
| Doing | Read |
|---|---|
| Find which structure doc to open | `PROJECT_STRUCTURE_DICTIONARY.md` |
| Architecture, package list | `PROJECT_STRUCTURE_OVERVIEW.md` |
| One library's API and deps | `PROJECT_STRUCTURE_LIBRARIES.md` |
| CI/CD, publishing | `PROJECT_STRUCTURE_BUILD.md`, `dotnet/PUBLISHING.md` |
| Writing/running tests | `PROJECT_STRUCTURE_TESTING.md` |
| XML doc standards | `PROJECT_STRUCTURE_CODE.md` |
| Diagrams | `PROJECT_STRUCTURE_VISUAL.md` |
| Add/rename a package, header rules | `CONTRIBUTING.md`, `dotnet/PUBLISHING.md` |
| Sign in with Anointed Automation | `docs/SIGN_IN_WITH_ANOINTED_AUTOMATION.md` |
| AI-facing package index | `llms.txt`, `llms.md`, `llms.json` |

## Landmines
- Any change under `js/` bumps and republishes the npm package; do not touch `js/anointed-sso/README.md` casually.
- Adding a package: no workflow or script list to edit; `.github/scripts/dotnet-packages.sh` finds every packable csproj and orders it by its references. Add the root README row and `dotnet/PUBLISHING.md`; never list packages in a workflow.
- Templates reference SSO and SSO.UI with `Version="*"` in `dotnet/templates/AnointedAutomation.Templates/content/*/*.csproj` (own packages are never pinned); version-increment must not pin them.
- SSO.Owin is net472: its tests target net48 only and run on Windows (`test-owin-windows` job). All .NET tests use xunit.
- When packages, versions, or public types change, update `llms.txt`, `llms.md`, `llms.json` in the same change.
- Publish order matters: Serialization, Shopify, Objects, Repository.Mongo, Objects.API, SSO, SSO.UI, Templates.
- NuGet README links must be absolute (relative links do not resolve on NuGet.org).
- Consumers use TreatWarningsAsErrors: do not mark shims `[Obsolete]`.
- Enum convention: value 0 of a public enum is `Unknown` or `None` ("not determined"). Deliberate exceptions, do not "fix" them: `MessageType.Error = 0` (AnointedAutomation.Logging, wire format; `MessageTypeTests`), `Enums.Sin.Blasphemy = 0`, and `SinId` / `SinCategory` in Concepts, which have no Unknown or None member at all because a sin is never unknown (use `SinId?` / `SinCategory?` for absence). `NoUnknownSinEnumsTests` fails if such a member is ever added.
- Naming (IDE1006, `.editorconfig`): rules cover types, interfaces (I prefix), methods, local functions and events. Property and field casing is the Anointed hybrid (value type members camelCase, reference type members PascalCase; `Serialization.Naming.NamingRules.ToHybrid`), which depends on the member type and cannot be written as an editorconfig rule, so no property or field rule exists. A type that mirrors a third-party API keeps the API names through `[JsonProperty]` / `[BsonElement]` on a PascalCase member; never rename a wire name.

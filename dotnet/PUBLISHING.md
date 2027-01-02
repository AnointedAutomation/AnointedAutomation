# Publishing AnointedAutomation NuGet Packages

The repository ships these packages to [NuGet.org](https://www.nuget.org/profiles/roku674):

- [AnointedAutomation.Algorithms](https://www.nuget.org/packages/AnointedAutomation.Algorithms/)
- [AnointedAutomation.Algorithms.Cli](https://www.nuget.org/packages/AnointedAutomation.Algorithms.Cli/) (`anointed-algo` dotnet tool; publish after Algorithms)
- [AnointedAutomation.Diffing](https://www.nuget.org/packages/AnointedAutomation.Diffing/) (publish after Algorithms)
- [AnointedAutomation.Analyzers](https://www.nuget.org/packages/AnointedAutomation.Analyzers/) (Roslyn analyzers; a development dependency that ships in `analyzers/dotnet/cs`, so it has no `lib/` folder and no dependencies)
- [AnointedAutomation.Analyzers.Cli](https://www.nuget.org/packages/AnointedAutomation.Analyzers.Cli/) (`anointed-analyze` dotnet tool, publish after Analyzers; runs the AA rules over any solution locally with JSON, SARIF and a baseline)
- [AnointedAutomation.SEO](https://www.nuget.org/packages/AnointedAutomation.SEO/)
- [AnointedAutomation.SEO.AspNetCore](https://www.nuget.org/packages/AnointedAutomation.SEO.AspNetCore/) (ASP.NET Core middleware; publish after SEO)
- [AnointedAutomation.SEO.Cli](https://www.nuget.org/packages/AnointedAutomation.SEO.Cli/) (`anointed-seo` dotnet tool; publish after SEO)
- [AnointedAutomation.GrantKit](https://www.nuget.org/packages/AnointedAutomation.GrantKit/)
- [AnointedAutomation.AdGrantsCompliance](https://www.nuget.org/packages/AnointedAutomation.AdGrantsCompliance/)
- [AnointedAutomation.AdGrantsCompliance.Cli](https://www.nuget.org/packages/AnointedAutomation.AdGrantsCompliance.Cli/) (`adgrants-lint` dotnet tool; publish after AdGrantsCompliance)
- [AnointedAutomation.A11yAudit](https://www.nuget.org/packages/AnointedAutomation.A11yAudit/)
- [AnointedAutomation.A11yAudit.Cli](https://www.nuget.org/packages/AnointedAutomation.A11yAudit.Cli/) (`anointed-a11y-audit` dotnet tool; publish after A11yAudit)
- [AnointedAutomation.DonationReceipts](https://www.nuget.org/packages/AnointedAutomation.DonationReceipts/)
- [AnointedAutomation.Deliverability](https://www.nuget.org/packages/AnointedAutomation.Deliverability/)
- [AnointedAutomation.Deliverability.Cli](https://www.nuget.org/packages/AnointedAutomation.Deliverability.Cli/) (`anointed-deliverability` dotnet tool; publish after Deliverability)
- [AnointedAutomation.Reporting](https://www.nuget.org/packages/AnointedAutomation.Reporting/) (publish after ETL)
- [AnointedAutomation.Search](https://www.nuget.org/packages/AnointedAutomation.Search/)
- [AnointedAutomation.APIMiddlewares](https://www.nuget.org/packages/AnointedAutomation.APIMiddlewares/)
- [AnointedAutomation.Concepts](https://www.nuget.org/packages/AnointedAutomation.Concepts/)
- [AnointedAutomation.Concepts.Anthropic](https://www.nuget.org/packages/AnointedAutomation.Concepts.Anthropic/) (optional Claude adapter; publish after Concepts)
- [AnointedAutomation.Concepts.Gemini](https://www.nuget.org/packages/AnointedAutomation.Concepts.Gemini/) (optional Gemini adapter; publish after Concepts)
- [AnointedAutomation.Concepts.OpenAI](https://www.nuget.org/packages/AnointedAutomation.Concepts.OpenAI/) (optional OpenAI adapter; publish after Concepts)
- [AnointedAutomation.Conscience.Cli](https://www.nuget.org/packages/AnointedAutomation.Conscience.Cli/) (`conscience` dotnet tool; publish after Concepts)
- [AnointedAutomation.ETL.Cli](https://www.nuget.org/packages/AnointedAutomation.ETL.Cli/) (`anointed-etl` dotnet tool; publish after Logging)
- [AnointedAutomation.AiUseGuard](https://www.nuget.org/packages/AnointedAutomation.AiUseGuard/) (prompt-side PII and sensitive-content redaction with an AI-use policy template; publish after Concepts)
- [AnointedAutomation.Serialization](https://www.nuget.org/packages/AnointedAutomation.Serialization/)
- [AnointedAutomation.Optimization](https://www.nuget.org/packages/AnointedAutomation.Optimization/) (publish after Serialization)
- [AnointedAutomation.Scheduling](https://www.nuget.org/packages/AnointedAutomation.Scheduling/)
- [AnointedAutomation.Shopify](https://www.nuget.org/packages/AnointedAutomation.Shopify/) (publish after Serialization)
- [AnointedAutomation.Enums](https://www.nuget.org/packages/AnointedAutomation.Enums/)
- [AnointedAutomation.Imaging](https://www.nuget.org/packages/AnointedAutomation.Imaging/)
- [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging/)
- [AnointedAutomation.GraphTheory](https://www.nuget.org/packages/AnointedAutomation.GraphTheory/) (publish after Algorithms)
- [AnointedAutomation.Matching](https://www.nuget.org/packages/AnointedAutomation.Matching/) (rune-aware normalized edit-distance similarity, weighted multi-field scoring with per-field contributions and a threshold ranker that flags ambiguous candidates without merging)
- [AnointedAutomation.DataMapper](https://www.nuget.org/packages/AnointedAutomation.DataMapper/) (publish after Algorithms)
- [AnointedAutomation.DataMigration](https://www.nuget.org/packages/AnointedAutomation.DataMigration/) (exact/fuzzy entity matching with normalized keys, bounded scoring, reviewable incomplete blocks, survivor policies and reviewer decisions; publish after DataQuality, Matching)
- [AnointedAutomation.ETL](https://www.nuget.org/packages/AnointedAutomation.ETL/) (publish after DataMapper, DataQuality, Matching, GraphTheory, Logging, RulesEngine)
- [AnointedAutomation.Mathematics](https://www.nuget.org/packages/AnointedAutomation.Mathematics/)
- [AnointedAutomation.Memory](https://www.nuget.org/packages/AnointedAutomation.Memory/)
- [AnointedAutomation.Compliance](https://www.nuget.org/packages/AnointedAutomation.Compliance/)
- [AnointedAutomation.Voice](https://www.nuget.org/packages/AnointedAutomation.Voice/)
- [AnointedAutomation.Objects](https://www.nuget.org/packages/AnointedAutomation.Objects/)
- [AnointedAutomation.Objects.API](https://www.nuget.org/packages/AnointedAutomation.Objects.API/)
- [AnointedAutomation.Repository.Mongo](https://www.nuget.org/packages/AnointedAutomation.Repository.Mongo/)
- [AnointedAutomation.Repository.MySql](https://www.nuget.org/packages/AnointedAutomation.Repository.MySql/)
- [AnointedAutomation.Repository.Relational](https://www.nuget.org/packages/AnointedAutomation.Repository.Relational/)
- [AnointedAutomation.Repository.Relational](https://www.nuget.org/packages/AnointedAutomation.Repository.Relational/)
- [AnointedAutomation.Repository.Snowflake](https://www.nuget.org/packages/AnointedAutomation.Repository.Snowflake/)
- [AnointedAutomation.Repository.SqlServer](https://www.nuget.org/packages/AnointedAutomation.Repository.SqlServer/) (native Microsoft.Data.SqlClient helper and generic repository; publish after Logging)
- [AnointedAutomation.SSO](https://www.nuget.org/packages/AnointedAutomation.SSO/)
- [AnointedAutomation.SSO](https://www.nuget.org/packages/AnointedAutomation.SSO/)
- [AnointedAutomation.SSO.Owin](https://www.nuget.org/packages/AnointedAutomation.SSO.Owin/) (.NET Framework 4.7.2; its tests also run on net48 in a Windows CI job)
- [AnointedAutomation.SSO.UI](https://www.nuget.org/packages/AnointedAutomation.SSO.UI/)
- [AnointedAutomation.Templates](https://www.nuget.org/packages/AnointedAutomation.Templates/) (`dotnet new` template pack, project at `templates/AnointedAutomation.Templates`)
- [AnointedAutomation.Webhooks](https://www.nuget.org/packages/AnointedAutomation.Webhooks/) (provider-independent webhook delivery decisions with no I/O; publish after Algorithms and Logging)
- [AnointedAutomation.Reconciliation](https://www.nuget.org/packages/AnointedAutomation.Reconciliation/) (match two record sets by key, currency and amount tolerance: matched pairs, unmatched records, conflicts, ambiguous sets and per-currency totals)
- [AnointedAutomation.StateMachines](https://www.nuget.org/packages/AnointedAutomation.StateMachines/) (define states, triggers, guarded transitions and terminal states once, then ask `Fire(currentState, trigger)` for an explicit result without storing state)
- [AnointedAutomation.Pagination](https://www.nuget.org/packages/AnointedAutomation.Pagination/) (validated offset page requests and results, keyset pagination by sort key plus a unique tie-breaker, and versioned round-trippable cursor tokens)
- [AnointedAutomation.Forms](https://www.nuget.org/packages/AnointedAutomation.Forms/) (pure, in-memory form schemas and validation: define text, number, boolean, date and choice fields with constraints, then validate a JSON submission and return every failure as a field id and a machine-readable error code)
- [AnointedAutomation.Notifications](https://www.nuget.org/packages/AnointedAutomation.Notifications/) (channel-independent messages, validation findings, per-channel formatting and delivery-channel resolution from recipient preferences)
- [AnointedAutomation.Pipelines](https://www.nuget.org/packages/AnointedAutomation.Pipelines/) (ordered sync and async processing stages with cancellation and one result naming the responsible stage; publish after Logging)
- [AnointedAutomation.Workflows](https://www.nuget.org/packages/AnointedAutomation.Workflows/) (offline immutable dependency graph of workflow steps that reports ready, running, succeeded, failed and blocked steps one event at a time; publish after Algorithms and StateMachines)
- [AnointedAutomation.Units](https://www.nuget.org/packages/AnointedAutomation.Units/) (typed quantities with explicit units for length, mass, duration and temperature: conversion, dimension checks, absolute temperature versus temperature difference and derived dimensions through multiplication and division)
- [AnointedAutomation.Firecrawl](https://www.nuget.org/packages/AnointedAutomation.Firecrawl/) (typed Firecrawl v2 client for product extraction and team credit usage: strict response validation, per-request timeout, Retry-After reporting and no automatic retries)
- [AnointedAutomation.OpenData](https://www.nuget.org/packages/AnointedAutomation.OpenData/) (Socrata SODA open-data client: tie-safe keyset paging, optional app token, per-request timeout, no automatic retries and no logging)
- [AnointedAutomation.RulesEngine](https://www.nuget.org/packages/AnointedAutomation.RulesEngine/) (evaluate typed conditions against supplied facts with three-valued logic, ordered evaluated expression ids and missing-fact, null-fact and type-mismatch problems)
- [AnointedAutomation.Utility](https://www.nuget.org/packages/AnointedAutomation.Utility/) (Command exit codes, field validation messages and regex execution with timeout logging.)
- [AnointedAutomation.WebCrawling](https://www.nuget.org/packages/AnointedAutomation.WebCrawling/) (Crawler identities and guarded outbound HTTP connections for SEO and middleware.)
- [AnointedAutomation.Concepts.Providers](https://www.nuget.org/packages/AnointedAutomation.Concepts.Providers/) (Language model options, schema conversion and retry handling for AI providers.)
- [AnointedAutomation.SolutionChecks](https://www.nuget.org/packages/AnointedAutomation.SolutionChecks/) (standalone `aa-solution` dotnet tool that checks C# duplicates within and across projects once per solution build; publish after the analyzers it reports against)
- [AnointedAutomation.Ownership](https://www.nuget.org/packages/AnointedAutomation.Ownership/) (ownership attributes, the freestanding OwnershipCell state machine and the hosted Owner<T> with move and exactly-once release)
- [AnointedAutomation.NativeMemory](https://www.nuget.org/packages/AnointedAutomation.NativeMemory/) (checked native memory buffers with aligned allocation, a span lease and exactly-once release)
- [AnointedAutomation.Ownership.Analyzers](https://www.nuget.org/packages/AnointedAutomation.Ownership.Analyzers/) (Roslyn analyzers for ownership: the shared ownership flow engine and rules AA1000 invalid ownership configuration, AA1001 use after move, AA1004 use after release, AA1005 double release and AA1008 abandoned owner at exit; the other AA1002/1003/1006/1007/1009-1015 ids are reserved for follow-up issues)

`AnointedAutomation.Objects.Mongo` still exists on NuGet.org but no longer lives in this repository and is not
published from it.

## Release flow

1. Work lands on `develop`.
2. Open a pull request from `develop` to `master`. The **Auto-Increment Version on PR** workflow
   (`.github/workflows/version-increment.yml`) bumps the patch version of every package whose folder has changes
   other than its `.csproj`, unless the version was already raised by hand. Patch rolls into minor at 9
   (`1.0.9` becomes `1.1.0`); the major version is never changed automatically.
3. Merge to `master`. The **Publish NuGet Packages** workflow (`.github/workflows/nuget-publish.yml`) builds and
   tests the solution in Release, then packs and pushes each package whose `<Version>` differs from the latest
   version on NuGet.org. Unchanged packages are skipped.

Publish order: Serialization, Optimization, Shopify, Objects, Repository.Mongo, Objects.API, SSO, SSO.UI, Templates, SEO,
SEO.AspNetCore, SEO.Cli, GrantKit, GraphTheory, AdGrantsCompliance, AdGrantsCompliance.Cli, A11yAudit, A11yAudit.Cli, Deliverability, Deliverability.Cli, AiUseGuard, Analyzers, Analyzers.Cli, then the rest. The templates reference `AnointedAutomation.SSO` and `AnointedAutomation.SSO.UI` with `Version="*"` in
`templates/AnointedAutomation.Templates/content/*/*.csproj`; our own packages are never pinned, and the
version-increment workflow does not touch those references.

Publishing uses [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) (OIDC
through `NuGet/login`), so no long lived API key is stored in the repository secrets.

## Release checklist

Run this for every release, before the `develop` to `master` pull request is opened and again after it merges. The
package list comes from the files that changed since the last release, so a package cannot be forgotten.

1. Find what changed. Take the last release commit on `master` (the previous `develop` to `master` merge) and list the
   changed files:

   ```bash
   git fetch origin --prune
   git diff --name-only <last-release> HEAD -- dotnet js python php swift android
   ```

   Every package folder in that output is part of the release.
2. Bump the version of each changed package above the version live on its registry, not above what the file says now.
   Policy: patch goes 0 to 9, then rolls into the minor (`1.0.9` to `1.1.0`); NEVER bump a major without the owner.
   - NuGet: `<Version>` in the csproj. Live version: `curl -s https://api.nuget.org/v3-flatcontainer/<id lowercase>/index.json`.
   - npm: `version` in `package.json`. Live version: `npm view <name> version`.
   - PyPI: `version` in the package metadata. Live version: `https://pypi.org/pypi/<name>/json`.
   - Maven Central: the version in the Gradle build. Live version: the package page on `search.maven.org`.
3. Check the package is in every list. `.github/scripts/check-package-lists.sh` does this for every packable .NET project
   and every public npm package, and the `package-lists` job in `build-and-test.yml` runs it on every pull request, so a
   gap fails the pull request. Run it by hand before you push. The lists:
   - .NET: the package list in this file. The publish workflows and `publish-packages.sh` need no entry: they find every
     packable csproj under `dotnet/` themselves (`.github/scripts/dotnet-packages.sh`, dependencies first).
   - npm: `.github/workflows/npm-publish.yml` finds `js/*/package.json` by itself, so a new folder needs no entry there.
   - PyPI and Maven: the matching workflow (`pypi-publish.yml`, `maven-publish.yml`); read it for how it finds packages.
   - Docs, for every package: the root `README.md` package table, `llms.txt`, `llms.md` and `llms.json`; for every .NET
     package also `PROJECT_STRUCTURE_LIBRARIES.md`. Use the package's own README for the one-line description and name only public
     APIs that exist in the code.
4. Add a `CHANGELOG.md` entry for the new version in each changed package folder that keeps one.
5. A new npm package is published by hand once (`npm publish --access public` from its folder), then its Trusted
   Publisher is set up on npmjs.com with `npm-publish.yml` as the workflow, so the workflow can publish later versions.
6. After the merge to `master`, open the workflow runs for that merge (**Publish NuGet Packages**, **Publish npm
   Packages**, and PyPI or Maven when they changed). Confirm each publish job passed, then confirm each new version is
   live with the registry commands from step 2. A green run that skipped a package because its version was already
   live is not a release of that package.

## Bumping a version by hand

For a minor or major release, edit `<Version>` in the package's `.csproj` before opening the pull request. The
automation leaves a version alone once it differs from `master`.

## Adding a new package

1. Create the project with the same package metadata as its siblings (`Title`, `Description`, `PackageTags`,
   `Version`, `Authors`, `PackageLicenseExpression`, `PackageReadmeFile`) and pack its `README.md`:

   ```xml
   <ItemGroup>
     <None Include="README.md" Pack="true" PackagePath="/" />
   </ItemGroup>
   ```

   `Directory.Build.props` adds the shared settings (XML documentation file, repository metadata) to every
   project except the tests automatically.
   New projects live under `dotnet/` and are added to `dotnet/AnointedAutomation.sln`.
2. Give the csproj a `<Version>`. The workflows find it by themselves and publish it after the packages it references;
   never list a package inside a workflow (agent tokens cannot push workflow files).
3. Add a row to the package table in the root `README.md` and to the list above, then finish the
   [Release checklist](#release-checklist): `llms.txt`, `llms.md`, `llms.json` and `PROJECT_STRUCTURE_LIBRARIES.md` too.
   `.github/scripts/check-package-lists.sh` fails the pull request until every list names the package.

The README is rendered on the NuGet.org package page, where relative links do not resolve. Use absolute
`https://` links in package READMEs.

## Manual publishing

Use this only when the workflow is unavailable. It needs the .NET 10 SDK and a NuGet.org API key. Run it
from the `dotnet/` folder.

```bash
cd dotnet
export NUGET_API_KEY=your_api_key
./publish-packages.sh
```

The script restores, builds and tests in Release, then pushes only the packages whose version differs from
NuGet.org.

To publish one package without the script (from `dotnet/`):

```bash
dotnet pack AnointedAutomation.Logging/AnointedAutomation.Logging.csproj --configuration Release --output ./nupkgs
dotnet nuget push ./nupkgs/AnointedAutomation.Logging.*.nupkg --api-key "$NUGET_API_KEY" --source https://api.nuget.org/v3/index.json
```

## Publishing PHP (Packagist)

- The PHP kit `anointedautomation/sso` is published from the root `composer.json` of this repo. There is no split repo
  and no publish workflow.
- One-time, by the owner: submit `https://github.com/AnointedAutomation/AnointedAutomation` on packagist.org and enable
  the GitHub hook (or the Packagist GitHub App) so new tags are picked up automatically.
- Packagist versions come from git tags. Swift (`swift-sso-release.yml`) uses plain semver tags (`1.2.3`) at the same repo
  root, so Swift and PHP share ONE tag stream: a Swift tag also becomes a PHP version, and tagging for PHP is a tag for
  Swift consumers too. Pick the next number with both in mind.
- A Composer dist install is trimmed by `.gitattributes` `export-ignore` (and `archive.exclude` in `composer.json` for
  `composer archive`); keep the two lists in step.

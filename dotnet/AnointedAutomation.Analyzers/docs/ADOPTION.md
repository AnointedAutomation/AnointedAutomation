# Adoption in AnointedAutomation (epic #810, issue #818)

Jesus is King ✝️

This repository publishes `AnointedAutomation.Analyzers` and now builds itself with them. Every rule starts as a
warning, never as a new build break, except **AA0006**, which is an error with zero hits. The counts below are from
`dotnet build dotnet/AnointedAutomation.sln -c Release -t:Rebuild` on 2026-12-11, the adoption change.

The build stays green because `dotnet/Directory.Build.props` lists AA0001 to AA0005 in `<WarningsNotAsErrors>`; each
project keeps `TreatWarningsAsErrors`, so the rule set is enforced without a surprise break.

## Counts at adoption

| Rule | Default | Hits | Fix | To zero |
|------|---------|------|-----|---------|
| AA0001 explicit type | Warning | 0 | code fix | adopted as a warning already satisfied |
| AA0002 string equality | Warning | 122 | code fix | [#930](https://github.com/AnointedAutomation/AnointedAutomation/issues/930) |
| AA0003 `is` constant comparison | Warning | 144 | code fix | [#931](https://github.com/AnointedAutomation/AnointedAutomation/issues/931) |
| AA0004 fallback default | Warning | 260 (156 tests, 104 packages) | none | [#932](https://github.com/AnointedAutomation/AnointedAutomation/issues/932) tests, [#933](https://github.com/AnointedAutomation/AnointedAutomation/issues/933) packages |
| AA0005 catch must log or rethrow | Warning | 68 | none | [#934](https://github.com/AnointedAutomation/AnointedAutomation/issues/934) |
| AA0006 empty catch | Error | 0 | none | already an error |

Every hit is a real break: the analyzers are semantic, so none of the false positives the regex reference
(`code_rule_sweep.py`) reported are counted. The regex's 146 `catch_no_log` false positives (typed-result returns,
delegation to a logging helper, CLI stderr and the cryptography no-oracle catches) are compliant by design here and are
not in the 68.

### AA0002, 122 hits

`AnointedAutomation.Compliance.Tests` 50, `AnointedAutomation.Cryptography.Tests` 14, `AnointedAutomation.Shopify.Tests`
10, `AnointedAutomation.Voice` 8, `AnointedAutomation.Voice.Tests` 8, `AnointedAutomation.Concepts.Anthropic.Tests` 8,
`AnointedAutomation.Concepts.Gemini.Tests` 8, `AnointedAutomation.Concepts.OpenAI.Tests` 6,
`AnointedAutomation.APIMiddlewares` 4, `AnointedAutomation.Repository.Mongo.Tests` 4,
`AnointedAutomation.Compliance` 2.

### AA0003, 144 hits

`AnointedAutomation.Search` 138 (mostly `is null` on option values), `AnointedAutomation.Serialization` 2,
`AnointedAutomation.Repository.Mongo` 2, `AnointedAutomation.Search.Tests` 2.

### AA0004, 260 hits

Test projects (156): `AnointedAutomation.APIMiddlewares.Tests` 70, `AnointedAutomation.Repository.Mongo.Tests` 32,
`AnointedAutomation.SEO.Tests` 26, `AnointedAutomation.Serialization.Tests` 16,
`AnointedAutomation.Concepts.OpenAI.Tests` 4, `AnointedAutomation.Shopify.Tests` 4,
`AnointedAutomation.Cryptography.Tests` 2, `AnointedAutomation.Voice.Tests` 2.

Packages (104): `AnointedAutomation.Objects` 32, `AnointedAutomation.Serialization` 26,
`AnointedAutomation.Repository.Mongo` 16, `AnointedAutomation.Optimization` 14, `AnointedAutomation.Logging` 4,
`AnointedAutomation.Compliance` 4, `AnointedAutomation.APIMiddlewares` 4, `AnointedAutomation.Search` 2,
`AnointedAutomation.Shopify` 2.

### AA0005, 68 hits

`AnointedAutomation.SEO` 28, `AnointedAutomation.SEO.Cli` 12, `AnointedAutomation.APIMiddlewares` 6,
`AnointedAutomation.Logging` 4, `AnointedAutomation.Voice` 4, `AnointedAutomation.Cryptography` 2,
`AnointedAutomation.Logging.Tests` 2, `AnointedAutomation.Cryptography.Tests` 2, `AnointedAutomation.Shopify` 2,
`AnointedAutomation.Voice.Tests` 2, `AnointedAutomation.APIMiddlewares.Tests` 2, `AnointedAutomation.SEO.Cli.Tests` 2.

## What the adoption changed

1. `dotnet/Directory.Build.props` references the analyzer assembly for every project except the two analyzer projects
   and their tests, with `PrivateAssets="all"` so the reference never reaches a nuspec. The code fixes are not
   referenced: they run in the IDE and in `dotnet format`, never in a build. It also exposes `IsTestProject` so AA0001
   can exempt tests, and lists AA0001 to AA0005 in `<WarningsNotAsErrors>`.
2. The root `.editorconfig` sets every rule's severity and this repository's AA0005 options:
   `aa0005.stderr_assemblies = *.Cli` and `aa0005.no_oracle_namespaces = AnointedAutomation.Cryptography`.
3. The empty catches the analyzer found are fixed, so AA0006 is an error from day one:
   `APIMiddlewares/Security/CountryDataRefresher.cs`, `APIMiddlewares/Security/IpAllowlistRefreshService.cs` and
   `Voice/VoiceClientConnection.cs` now say why the catch is quiet and return; `Cryptography.Tests/EnvelopeFuzzTests.cs`
   counts a rejected mutation and asserts every iteration ended in one of the two allowed ways;
   `APIMiddlewares.Tests/EndpointAccessMiddlewareTests.cs` asserts which exception arrived;
   `SEO.Cli.Tests/SeoCliTests.cs` records why a temp directory cleanup was skipped.

   The three "empty catches" the regex reported in tests were false positives: the `SOC2` control test (two of them)
   and the JavaScript sample in a string literal are text, not C# catch blocks, and `EnvelopeFuzzTests` is a real one
   that is now explicit.

## Plan to zero

Each follow-up takes one rule and one project group to zero, then flips it. The order is largest count first, packages
before tests:

- [ ] [#930](https://github.com/AnointedAutomation/AnointedAutomation/issues/930) AA0002, 122 hits, code fix.
- [ ] [#931](https://github.com/AnointedAutomation/AnointedAutomation/issues/931) AA0003, 144 hits, code fix.
- [ ] [#932](https://github.com/AnointedAutomation/AnointedAutomation/issues/932) AA0004 in the test projects, 156 hits.
- [ ] [#933](https://github.com/AnointedAutomation/AnointedAutomation/issues/933) AA0004 in the packages, 104 hits.
- [ ] [#934](https://github.com/AnointedAutomation/AnointedAutomation/issues/934) AA0005, 68 hits.

A rule is flipped to `error` and removed from `<WarningsNotAsErrors>` in the same pull request that takes its count to
zero, and `CONTRIBUTING.md` and this page are updated with it. The final pull request deletes the `<WarningsNotAsErrors>`
line.

## Measuring again

```bash
cd dotnet
dotnet build AnointedAutomation.sln -c Release -t:Rebuild > /tmp/analyzers.log 2>&1
grep -oE '\bAA000[1-6]\b' /tmp/analyzers.log | sort | uniq -c
```

`-t:Rebuild` matters: an up-to-date project does not recompile, so an incremental build reports fewer hits.

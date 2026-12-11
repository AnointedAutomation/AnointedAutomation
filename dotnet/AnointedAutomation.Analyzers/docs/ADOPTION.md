# Adoption in AnointedAutomation (epic #810, issue #818)

Jesus is King ✝️

This repository publishes `AnointedAutomation.Analyzers` and now builds itself with them. Every rule starts as a
warning, never as a new build break, except **AA0006**, which is an error with zero hits. The counts below are the real
analyzer output of `dotnet build dotnet/AnointedAutomation.sln -c Release -t:Rebuild` on 2026-12-11, the adoption
change. They are semantic, so a hit is a real violation: the regex reference `code_rule_sweep.py` counted shapes that
the analyzer accepts by design (a typed-result `catch` that returns, a catch that delegates to a logging helper, the CLI
writing to stderr, the cryptography no-oracle catches).

The build stays green because `dotnet/Directory.Build.props` lists AA0001 to AA0005 in `<WarningsNotAsErrors>`; every
project keeps `TreatWarningsAsErrors`, so the rules are enforced without a surprise break. AA0006 is not in that list.

## Counts at adoption

Totals: AA0001 0, AA0002 61, AA0003 72, AA0004 130, AA0005 36, AA0006 0. That is 299 warnings and no errors.

AA0001 and AA0006 report nothing: the explicit-type principle was already followed, and every empty catch is fixed (see
below), which is why AA0006 is an error from day one.

| Rule | Project | Count |
|------|---------|-------|
| AA0002 | AnointedAutomation.Compliance.Tests | 25 |
| AA0002 | AnointedAutomation.Cryptography.Tests | 7 |
| AA0002 | AnointedAutomation.Shopify.Tests | 5 |
| AA0002 | AnointedAutomation.Concepts.Anthropic.Tests | 4 |
| AA0002 | AnointedAutomation.Concepts.Gemini.Tests | 4 |
| AA0002 | AnointedAutomation.Voice | 4 |
| AA0002 | AnointedAutomation.Voice.Tests | 4 |
| AA0002 | AnointedAutomation.Concepts.OpenAI.Tests | 3 |
| AA0002 | AnointedAutomation.APIMiddlewares | 2 |
| AA0002 | AnointedAutomation.Repository.Mongo.Tests | 2 |
| AA0002 | AnointedAutomation.Compliance | 1 |
| AA0003 | AnointedAutomation.Search | 69 |
| AA0003 | AnointedAutomation.Repository.Mongo | 1 |
| AA0003 | AnointedAutomation.Search.Tests | 1 |
| AA0003 | AnointedAutomation.Serialization | 1 |
| AA0004 | AnointedAutomation.APIMiddlewares.Tests | 35 |
| AA0004 | AnointedAutomation.Objects | 16 |
| AA0004 | AnointedAutomation.Repository.Mongo.Tests | 16 |
| AA0004 | AnointedAutomation.SEO.Tests | 13 |
| AA0004 | AnointedAutomation.Serialization | 13 |
| AA0004 | AnointedAutomation.Repository.Mongo | 8 |
| AA0004 | AnointedAutomation.Serialization.Tests | 8 |
| AA0004 | AnointedAutomation.Optimization | 7 |
| AA0004 | AnointedAutomation.APIMiddlewares | 2 |
| AA0004 | AnointedAutomation.Compliance | 2 |
| AA0004 | AnointedAutomation.Concepts.OpenAI.Tests | 2 |
| AA0004 | AnointedAutomation.Logging | 2 |
| AA0004 | AnointedAutomation.Shopify.Tests | 2 |
| AA0004 | AnointedAutomation.Cryptography.Tests | 1 |
| AA0004 | AnointedAutomation.Search | 1 |
| AA0004 | AnointedAutomation.Shopify | 1 |
| AA0004 | AnointedAutomation.Voice.Tests | 1 |
| AA0005 | AnointedAutomation.SEO | 14 |
| AA0005 | AnointedAutomation.SEO.Cli | 6 |
| AA0005 | AnointedAutomation.APIMiddlewares | 3 |
| AA0005 | AnointedAutomation.Concepts | 3 |
| AA0005 | AnointedAutomation.Logging | 2 |
| AA0005 | AnointedAutomation.Voice | 2 |
| AA0005 | AnointedAutomation.APIMiddlewares.Tests | 1 |
| AA0005 | AnointedAutomation.Cryptography | 1 |
| AA0005 | AnointedAutomation.Cryptography.Tests | 1 |
| AA0005 | AnointedAutomation.Logging.Tests | 1 |
| AA0005 | AnointedAutomation.Shopify | 1 |
| AA0005 | AnointedAutomation.Voice.Tests | 1 |

AA0005 rose from the epic's 34 to 36 when the rule stopped counting log calls it cannot verify (#816). The
`AnointedAutomation.Logging` counts are the union of its two target frameworks, `net472` and `net10.0`.

## Plan to zero

One row is one follow-up issue, largest count first, and packages before tests inside a rule. `pts` is one point per 20
hits rounded up, capped at 8 per row. The fix mode for AA0001 to AA0003 is the code fix, run repository-wide with
`dotnet format analyzers --diagnostics AA000N`; AA0004 and AA0005 have no code fix, so they are manual. The exact file
list for a row is the `AA000N` warning lines for those projects in the measurement build.

| Order | Rule | Projects | Count | Fix mode | pts |
|-------|------|----------|-------|----------|-----|
| 1 | AA0004 | test projects: APIMiddlewares.Tests, Repository.Mongo.Tests, SEO.Tests, Serialization.Tests, Concepts.OpenAI.Tests, Shopify.Tests, Cryptography.Tests, Voice.Tests | 78 | manual | 4 |
| 2 | AA0003 | Search, Repository.Mongo, Serialization, Search.Tests | 72 | `dotnet format analyzers --diagnostics AA0003` | 4 |
| 3 | AA0002 | Compliance.Tests, Cryptography.Tests, Shopify.Tests, Concepts.Anthropic.Tests, Concepts.Gemini.Tests, Voice, Voice.Tests, Concepts.OpenAI.Tests, APIMiddlewares, Repository.Mongo.Tests, Compliance | 61 | `dotnet format analyzers --diagnostics AA0002` | 4 |
| 4 | AA0004 | packages: Objects, Serialization, Repository.Mongo, Optimization, APIMiddlewares, Compliance, Logging, Search, Shopify | 52 | manual | 3 |
| 5 | AA0005 | SEO, SEO.Cli, APIMiddlewares, Concepts, Logging, Voice, Cryptography, Shopify and their tests | 36 | manual | 2 |

The maintainers filed the rows as issues: row 1 [#932](https://github.com/AnointedAutomation/AnointedAutomation/issues/932),
row 2 [#931](https://github.com/AnointedAutomation/AnointedAutomation/issues/931),
row 3 [#930](https://github.com/AnointedAutomation/AnointedAutomation/issues/930),
row 4 [#933](https://github.com/AnointedAutomation/AnointedAutomation/issues/933),
row 5 [#934](https://github.com/AnointedAutomation/AnointedAutomation/issues/934).

A rule is flipped to `error` and removed from `<WarningsNotAsErrors>` in the same pull request that takes its count to
zero, and this page and `CONTRIBUTING.md` are updated with it. The final pull request deletes the `<WarningsNotAsErrors>`
line.

## What the adoption changed

1. `dotnet/Directory.Build.props` references the analyzer assembly for every project except the two analyzer projects
   and their tests, with `PrivateAssets="all"` so the reference never reaches a nuspec. The code fixes are not
   referenced: they run in the IDE and in `dotnet format`, never in a build. It also exposes `IsTestProject` so AA0001
   can exempt tests, and lists AA0001 to AA0005 in `<WarningsNotAsErrors>`.
2. The root `.editorconfig` sets every rule's severity (AA0001 to AA0005 `warning`, AA0006 `error`) and this
   repository's AA0005 options: `aa0005.stderr_assemblies = *.Cli` and
   `aa0005.no_oracle_namespaces = AnointedAutomation.Cryptography`. `aa0005.logger_methods` is unset on purpose, so the
   built-in default list applies and cannot drift.
3. The empty catches are fixed, so AA0006 is an error from day one: `APIMiddlewares/Security/CountryDataRefresher.cs`,
   `APIMiddlewares/Security/IpAllowlistRefreshService.cs` and `Voice/VoiceClientConnection.cs` now say why the catch is
   quiet and return; `Cryptography.Tests/EnvelopeFuzzTests.cs` counts a rejected mutation and asserts every iteration
   ended in one of the two allowed ways; `APIMiddlewares.Tests/EndpointAccessMiddlewareTests.cs` asserts which exception
   arrived; `SEO.Cli.Tests/SeoCliTests.cs` deletes its temp directory without a catch, because a cleanup failure in a
   test is a real failure.

   The empty catches the regex reported in `Soc2ControlTests.cs` are C# source inside string literals, not catches.

## Measuring again

```bash
cd dotnet
dotnet build AnointedAutomation.sln -c Release -t:Rebuild -clp:NoSummary > /tmp/analyzers.log 2>&1
# Each warning is printed inline and again in its project's summary: de-duplicate the whole line,
# file and line included, before counting, or every hit counts twice.
grep -E "warning AA000[1-6]:" /tmp/analyzers.log | sort -u > /tmp/analyzers-warnings.log
grep -oE "warning AA000[1-6]" /tmp/analyzers-warnings.log | sort | uniq -c
sed -E 's/.*warning (AA000[1-6]).*\[([^]]+)\]$/\1 \2/' /tmp/analyzers-warnings.log | sort | uniq -c
```

`-t:Rebuild` matters: an up-to-date project does not recompile, so an incremental build reports fewer hits.
`-clp:NoSummary` turns off the end-of-build summary, though `dotnet build` applies its own console logger
parameters over it (still true on SDK 10.0.405), so
`dotnet msbuild AnointedAutomation.sln -t:Rebuild -p:Configuration=Release -clp:NoSummary` is the run where each
warning appears exactly once. Either way the `sort -u` above is what makes the totals right: the raw log holds
598 lines for the 299 warnings counted here.

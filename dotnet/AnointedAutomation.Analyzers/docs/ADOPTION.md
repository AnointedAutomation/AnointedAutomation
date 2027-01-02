# Adoption in AnointedAutomation (epic #810, issue #818)

Jesus is King ✝️

This repository publishes `AnointedAutomation.Analyzers` and now builds itself with them. Every rule starts as a
warning, never as a new build break, except **AA0002**, **AA0003**, **AA0004**, **AA0005** and **AA0006**, which are errors with zero hits.
The counts below are the real analyzer output of `dotnet build dotnet/AnointedAutomation.sln -c Release -t:Rebuild` on
2026-12-11, the adoption change. They are semantic, so a hit is a real violation: the regex reference
`code_rule_sweep.py` counted shapes that the analyzer accepts by design (a typed-result `catch` that returns, a catch
that delegates to a logging helper, the CLI writing to stderr, the cryptography no-oracle catches).

The build stays green because `dotnet/Directory.Build.props` lists AA0001 in `<WarningsNotAsErrors>`; every
project keeps `TreatWarningsAsErrors`, so the rules are enforced without a surprise break. AA0002, AA0003, AA0004,
AA0005 and AA0006 are not in that list.

## Counts at adoption

Current totals: AA0001 0, AA0002 0, AA0003 0, AA0004 0, AA0005 0, AA0006 0. AA0004
reached zero in #933 (the package half) and #932 (the test projects), and #932 then made the rule an error. AA0002
reached zero in #930, AA0003 in #931, and AA0005 in #934, which then made each rule an error.

AA0001, AA0002, AA0003, AA0004, AA0005 and AA0006 report nothing: the explicit-type principle was already followed, every
string comparison names its `StringComparison`, every `is` constant comparison is now `==` or `!=`, every fallback
default is replaced by an explicit null check or a fail-fast throw, every catch logs the exception at Warning or higher
or rethrows it, and every empty catch is fixed (see below), which is why AA0002, AA0003, AA0004, AA0005 and AA0006 are
errors.

| Rule | Project | Count |
|------|---------|-------|
| AA0005 | all projects | 0 (done in #934) |

AA0005 rose from the epic's 34 to 36 when the rule stopped counting log calls it cannot verify (#816), then reached
zero in #934, which made the rule an error. The `AnointedAutomation.Logging` counts were the union of its two target
frameworks, `net472` and `net10.0`.

AA0002, AA0003 and AA0005 are not in the table: #930, #931 and #934 fixed every hit and made each rule an error, so
they now report 0.

## AA0019 (parameter count, replaces Sonar S107)

AA0019 is an error by default in the package, so every consumer that installs it enforces it. This repository adopts it
the way it adopted AA0001: `.editorconfig` sets it to `warning` and `dotnet/Directory.Build.props` lists it in
`<WarningsNotAsErrors>`, because the rule counts every parameter (optional and caller-info ones too, which S107 did
not) and the existing hits have not been measured by a full build yet. The follow-up is one issue per project group
with a hit: add the smaller overload or group the parameters into a type, then flip AA0019 to `error` and remove it
from `<WarningsNotAsErrors>` in the pull request that takes the count to zero.

## AA0025 and AA0026 (duplicate string literals and commented-out code, replace Sonar S1192 and S125)

AA0025 and AA0026 are errors by default in the package, so every consumer that installs it enforces them. This
repository adopts them the way it adopted AA0019: `.editorconfig` sets both to `warning` and
`dotnet/Directory.Build.props` lists them in `<WarningsNotAsErrors>`, because the existing hits have not been measured
by a full build yet. The follow-up is one issue per project group with a hit: move the repeated literals to consts and
delete the commented-out code, then flip the rule to `error` and remove it from `<WarningsNotAsErrors>` in the pull
request that takes the count to zero.

## Plan to zero

One row is one follow-up issue, largest count first, and packages before tests inside a rule. `pts` is one point per 20
hits rounded up, capped at 8 per row. The fix mode for AA0001 to AA0003 is the code fix, run repository-wide with
`dotnet format analyzers --diagnostics AA000N`; AA0004 and AA0005 have no code fix, so they are manual. The exact file
list for a row is the `AA000N` warning lines for those projects in the measurement build.

| Order | Rule | Projects | Count | Fix mode | pts |
|-------|------|----------|-------|----------|-----|
| 1 | AA0004 | test projects: APIMiddlewares.Tests, Repository.Mongo.Tests, SEO.Tests, Serialization.Tests, Concepts.OpenAI.Tests, Shopify.Tests, Cryptography.Tests, Voice.Tests | 0 (done in #932) | manual | 4 |
| 2 | AA0003 | Search, Repository.Mongo, Serialization, Search.Tests | 0 (done in #931) | `dotnet format analyzers --diagnostics AA0003` | 4 |
| 3 | AA0002 | Compliance.Tests, Cryptography.Tests, Shopify.Tests, Concepts.Anthropic.Tests, Concepts.Gemini.Tests, Voice, Voice.Tests, Concepts.OpenAI.Tests, APIMiddlewares, Repository.Mongo.Tests, Compliance | 0 (done in #930) | `dotnet format analyzers --diagnostics AA0002` | 4 |
| 4 | AA0004 | packages: Objects, Serialization, Repository.Mongo, Optimization, APIMiddlewares, Compliance, Logging, Search, Shopify | 0 (done in #933) | manual | 2 |
| 5 | AA0005 | SEO, SEO.Cli, APIMiddlewares, Concepts, Logging, Voice, Cryptography, Shopify and their tests | 0 (done in #934) | manual | 2 |

The maintainers filed the rows as issues: row 1 [#932](https://github.com/AnointedAutomation/AnointedAutomation/issues/932),
row 2 [#931](https://github.com/AnointedAutomation/AnointedAutomation/issues/931),
row 3 [#930](https://github.com/AnointedAutomation/AnointedAutomation/issues/930),
row 4 [#933](https://github.com/AnointedAutomation/AnointedAutomation/issues/933),
row 5 [#934](https://github.com/AnointedAutomation/AnointedAutomation/issues/934).

Rows 4 and 1 ship together by owner decision, in one pull request that closes both #932 and #933: #933 has no pull
request of its own, and the flip only makes sense once AA0004 is at zero in the packages and in the test projects. The
packages land first, so the rule never fails a build on a hit the same change did not fix.

A rule is flipped to `error` and removed from `<WarningsNotAsErrors>` in the same pull request that takes its count to
zero, and this page and `CONTRIBUTING.md` are updated with it. The final pull request deletes the
`<WarningsNotAsErrors>` line.

## What the adoption changed

1. `dotnet/Directory.Build.props` references the analyzer assembly for every project except the two analyzer projects
   and their tests, with `PrivateAssets="all"` so the reference never reaches a nuspec. The code fixes are not
   referenced: they run in the IDE and in `dotnet format`, never in a build. It also exposes `IsTestProject` so AA0001
   can exempt tests, and lists AA0001 in `<WarningsNotAsErrors>`.
2. The root `.editorconfig` sets every rule's severity (AA0001 `warning`, AA0002, AA0003, AA0004, AA0005 and AA0006
   `error`) and this repository's AA0005 options: `aa0005.stderr_assemblies = *.Cli, AnointedAutomation.Logging` and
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
warning appears exactly once. Either way the `sort -u` above is what makes the totals right: at adoption the raw log
held 572 lines for the 286 warnings counted then.

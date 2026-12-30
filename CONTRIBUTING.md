# Contributing

Jesus is King ✝️

Join the open-source channel on our Discord to talk with other contributors: [https://discord.gg/YFyWNYbBvQ](https://discord.gg/YFyWNYbBvQ)

## Repository layout

Code is grouped by language: .NET projects live in `dotnet/` (solution `dotnet/AnointedAutomation.sln`),
JavaScript / TypeScript packages live in `js/<package>/`. A new language gets its own top-level folder and its
own CI workflow in `.github/workflows/`; workflows set `working-directory` to their folder.

## File header standard

Every source file starts with the Anointed copyright line, using the comment syntax of its language, and it always ends with "Jesus is King ✝️":

```csharp
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
```

- Shell and YAML: `# ...`. CSS: `/* ... */`. HTML: `<!-- ... -->` (after `<!doctype html>`).
- A dated variant (`... https://www.alexanderfields.me on <date> Jesus is King ✝️`) is fine in non-C# files. C# files must use the exact template line, because IDE0073 checks it.
- In C# files the copyright line is followed by one blank line (IDE0073 expects the template and then a blank line). Any other leading comments, such as the derivation and MIT notice that files derived from third party code (for example ShopifySharp) keep, go below that blank line.
- Every README.md carries "Jesus is King ✝️" on its own line right under the title.
- `.editorconfig` sets `file_header_template` (IDE0073, severity warning) so the IDE inserts the line for new C# files.

## Coding rules enforced by the build

`AnointedAutomation.Analyzers` runs on every project in this repository (see `dotnet/Directory.Build.props`), so
these rules fail the build in every repository that installs the package:

| ID | Rule | Doc |
|----|------|-----|
| AA0001 | Use an explicit type instead of `var` (test projects are exempt by default) | [AA0001](dotnet/AnointedAutomation.Analyzers/docs/AA0001.md) |
| AA0002 | Compare strings with `string.Equals` and a `StringComparison` | [AA0002](dotnet/AnointedAutomation.Analyzers/docs/AA0002.md) |
| AA0003 | Use `==` or `!=` instead of an `is` constant comparison | [AA0003](dotnet/AnointedAutomation.Analyzers/docs/AA0003.md) |
| AA0004 | Do not hide a missing value with a fallback default | [AA0004](dotnet/AnointedAutomation.Analyzers/docs/AA0004.md) |
| AA0005 | Log the exception at Warning or higher, or rethrow it | [AA0005](dotnet/AnointedAutomation.Analyzers/docs/AA0005.md) |
| AA0006 | No empty catch (Error) | [AA0006](dotnet/AnointedAutomation.Analyzers/docs/AA0006.md) |
| AA0019 | At most 7 parameters unless a smaller overload exists (Error in the package; replaces Sonar S107; a warning here while existing hits are worked off) | [AA0019](dotnet/AnointedAutomation.Analyzers/docs/AA0019.md) |
| AA0020 | Test sufficiency: a test file declaring tests must carry the theoretical-foundations checklist (warning); plain objects, DTOs, records and generated code are exempt | [AA0020](dotnet/AnointedAutomation.Analyzers/docs/AA0020.md) |

Every rule is configurable through `.editorconfig`. AA0001 is adopted as a warning while the existing hits
are worked off; each one becomes an error in the pull request that takes its count to zero. AA0002 (string equality,
#930), AA0003 (is constant comparisons, #931), AA0004, AA0005 (#934) and AA0006 are errors with zero hits. The counts and the plan are in
`dotnet/AnointedAutomation.Analyzers/docs/ADOPTION.md`.

## Adding an algorithm

Algorithms live in `AnointedAutomation.Algorithms` as plain public static methods, so any .NET code calls one directly. Anyone may open a pull request that adds or improves an algorithm. To add one:

1. Write one `public static` method per algorithm in a class of its library area, in a pattern-named folder and namespace (`Circular`, `QrCode`, and so on), and give it a complete `[Algorithm]` attribute with a `Pattern` in plain words:

```csharp
[Algorithm(
    "wrap-add",
    "Anything that wraps around: clocks, compass headings, weekdays, months, ring buffers, rotating schedules.",
    "value (long), step (long, may be negative), size (long > 0)",
    "long in [0, size)",
    "wrap-add 11 3 12 => 2")]
public static long WrapAdd(long value, long step, long size)
```

2. Use a kebab-case name that is unique in the assembly. Every parameter and the return value must be `long`, `int`, `double`, `decimal`, `bool` or `string`, because those six types cross a command line; `AlgorithmCatalog` refuses any other type when it builds. Invalid input throws; never return a fallback value.
3. Add XML doc comments to the method, including its parameters, result and exception.
4. Add xunit tests next to the existing ones in `AnointedAutomation.Algorithms.Tests`, for normal, edge and invalid input. Each test carries a doc comment that says what it proves.
5. Improve an existing algorithm in place instead of adding a near-duplicate, and never use `V2`, `New` or `Legacy` in a name.
6. Bump the patch version in `AnointedAutomation.Algorithms.csproj` (for example 1.1.2 to 1.1.3), because a new or improved algorithm is a feature in a library consumers pin. Adding or improving an algorithm bumps only the patch number, never the minor or major one.
7. Update `dotnet/AnointedAutomation.Algorithms/README.md` and the root `llms.txt`, `llms.md` and `llms.json`.

The `anointed-algo` tool reads the same attribute, so a new algorithm answers `anointed-algo list`, `describe` and a direct call without any code change in the tool (the calculator reads the catalog).

## Releasing packages

Every release follows the [Release checklist](dotnet/PUBLISHING.md#release-checklist): version bumps above the live
registry version, every publish list, the docs lists and the changelog. `.github/scripts/check-package-lists.sh` runs on
every pull request and fails when a publishable package is missing from a list; run it before you push.

## Keep llms.* in sync

When a package is added, renamed, re-versioned, or changes its dependencies or key public types, update the root `llms.txt`, `llms.md` and `llms.json` in the same change. Only name public APIs that exist in the code.

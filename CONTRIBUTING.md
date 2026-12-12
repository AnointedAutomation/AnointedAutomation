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

Every rule is configurable through `.editorconfig`. AA0001 to AA0005 are adopted as warnings while the existing hits are
worked off; each one becomes an error in the pull request that takes its count to zero. The counts and the plan are in
`dotnet/AnointedAutomation.Analyzers/docs/ADOPTION.md`.

## Adding an algorithm

Algorithms live in `AnointedAutomation.Algorithms` as plain public static methods, so any .NET code calls one directly. To add one:

1. Write the method in a class of its library area (`Circular`, `QrCode`, and so on) and give it the `[Algorithm]` attribute:

```csharp
[Algorithm(
    "wrap-add",
    "Anything that wraps around: clocks, compass headings, weekdays, months, ring buffers, rotating schedules.",
    "value (long), step (long, may be negative), size (long > 0)",
    "long in [0, size)",
    "wrap-add 11 3 12 => 2")]
public static long WrapAdd(long value, long step, long size)
```

2. Use a kebab-case name that is unique in the assembly. Every parameter and the return value must be `long`, `int`, `double`, `decimal`, `bool` or `string`, because those six types cross a command line; `AlgorithmCatalog` refuses any other type when it builds.
3. Add unit tests next to the existing ones in `AnointedAutomation.Algorithms.Tests`.
4. Bump the patch version in `AnointedAutomation.Algorithms.csproj` (for example 1.1.2 to 1.1.3), because a new algorithm is a feature in a library consumers pin.
5. Update `dotnet/AnointedAutomation.Algorithms/README.md` and the root `llms.txt`, `llms.md` and `llms.json`.

The `anointed-algo` tool reads the same attribute, so a new algorithm answers `anointed-algo list`, `describe` and a direct call without any code change in the tool.

## Keep llms.* in sync

When a package is added, renamed, re-versioned, or changes its dependencies or key public types, update the root `llms.txt`, `llms.md` and `llms.json` in the same change. Only name public APIs that exist in the code.

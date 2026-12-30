# AnointedAutomation.Analyzers

Jesus is King ✝️

For cross-project duplicate detection, see [AnointedAutomation.SolutionChecks](../AnointedAutomation.SolutionChecks/README.md). The AA0020 check runs once per command-line solution build.

Roslyn analyzers for the Anointed Automation conventions. The package installs as a development dependency: its
assemblies go to `analyzers/dotnet/cs`, so it adds no reference and no `lib/` folder to your project.

## Installation

```bash
dotnet add package AnointedAutomation.Analyzers
```

## Rules

| ID | Title | Default | Docs |
|----|-------|---------|------|
| AA0001 | Use an explicit type instead of `var` | Warning, code fix | [AA0001](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0001.md) |
| AA0002 | Compare strings with `string.Equals` and a `StringComparison` | Warning, code fix | [AA0002](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0002.md) |
| AA0003 | Use `==` or `!=` instead of an `is` constant comparison | Warning, code fix | [AA0003](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0003.md) |
| AA0004 | Do not hide a missing value with a fallback default | Warning, no fix | [AA0004](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0004.md) |
| AA0005 | Log the exception at Warning or higher, or rethrow it | Warning, no fix | [AA0005](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0005.md) |
| AA0006 | No empty catch | Error, no fix | [AA0006](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0006.md) |
| AA0007 | Use the Anointed hybrid member casing | Warning, code fix | [AA0007](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0007.md) |
| AA0011 | Order sections, accessibility groups and events | Info, code fix | [Ordering](#member-ordering) |
| AA0012 | Alphabetize fields within each group | Info, code fix | [Ordering](#member-ordering) |
| AA0013 | Alphabetize properties within each accessibility group | Info, code fix | [Ordering](#member-ordering) |
| AA0014 | Alphabetize methods within each accessibility group | Info, code fix | [Ordering](#member-ordering) |
| AA0015 | Place instance value fields before reference fields | Info, code fix | [Ordering](#member-ordering) |
| AA0016 | Order constructors by increasing parameter count | Info, code fix | [Ordering](#member-ordering) |
| AA0017 | Keep overloads together within each accessibility group | Info, code fix | [Ordering](#member-ordering) |
| AA0018 | Alphabetize nested types | Info, code fix | [Ordering](#member-ordering) |
| AA0019 | Keep a method, constructor, local function or delegate to 7 parameters unless a smaller overload exists | Error, no fix | [AA0019](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0019.md) |
| AA0027 | Empty block | Error, no fix | [AA0027](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0027.md) |
| AA0028 | Merge nested if statements | Error, no fix | [AA0028](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0028.md) |
| AA0029 | Reflection bypasses accessibility | Error, no fix | [AA0029](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0029.md) |
| AA0030 | Unconstrained generic compared to null | Error, no fix | [AA0030](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0030.md) |
| AA0031 | Filter with Where instead of an if inside the loop | Error, no fix | [AA0031](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0031.md) |

The docs index is [docs/README.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/README.md).

Every rule is semantic (symbols and operations, never a regex over source text) and every rule is configurable through
`.editorconfig`; each page lists its keys.

## Configuration

Every rule declares the default it uses, so an unset key is never the same as a bad one. A value that cannot be read
is not ignored: the rule keeps its default and reports **AA9000** (error) as `Invalid analyzer option <key>: <value>`.

| Key | Kind | Notes |
|-----|------|-------|
| `build_property.IsTestProject` | bool, supplied by MSBuild | Read by `AnalyzerOptionsReader.IsTestProject`; true when the assembly name also ends with `.Tests` or `.Test`. |
| `dotnet_diagnostic.AA0001.severity` … `AA0031.severity` | severity | The standard .editorconfig severity for each rule. |
| `aa0019.max_parameters` | int 1-255, default `7` | AA0019: the most parameters a method or constructor may have without a smaller overload. |
| `aa0005.logger_methods` | list | AA0005: the logger methods that count, as `Namespace.Type.Method`. |
| `aa0005.max_delegation_depth` | int 0-5, default `2` | AA0005: how many same-compilation helpers are followed. |
| `aa0005.logging_helpers` | list | AA0005: helpers in other assemblies that log or rethrow. |
| `aa0005.stderr_assemblies` | list of globs | AA0005: assemblies where `Console.Error` counts as logging, for example `*.Cli`. |
| `aa0005.no_oracle_namespaces` | list of prefixes | AA0005: namespaces where a constant-only catch is compliant. |
| `aa0005.allow_exception_flow_to_result` | bool, default `true` | AA0005: accept the exception flowing into a result, a member or an `out`/`ref` argument. |
| `aa0005.ignored_exception_types` | list | AA0005: exception types a catch may handle without logging. |

Each rule's page lists the kinds, the defaults and a sample `.editorconfig`.

## SonarAnalyzer S107

AA0019 replaces S107 ("too many parameters"). The package ships `build/AnointedAutomation.Analyzers.globalconfig`, added
as a global analyzer config by `build/AnointedAutomation.Analyzers.props`, which sets `dotnet_diagnostic.S107.severity = none`
at `global_level = 1000` so it wins over a consumer's own global config (see [AA0019](docs/AA0019.md)).

## Generated code

No rule reports in generated code. `GeneratedCode.IsGenerated` recognizes a file whose path ends with `.g.cs`,
`.g.i.cs` or `.designer.cs`, a file that starts with an `<auto-generated>` comment, and a file that carries a
`[GeneratedCode]` attribute.

## License

MIT. Copyright © Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).

## Member ordering

The package reports suggestions by default. Set each ID to error in the consuming repository to enforce ordering during compilation.


AA0011–AA0018 check each class, record, struct and interface declaration independently.
AA0008–AA0010 are reserved for XML documentation (#1212) and AA0020–AA0026 are reserved for other packages. Generated declarations are skipped.
The order is constants, static readonly fields, other static fields, readonly instance fields,
other instance fields, constructors, properties, events, methods and nested types.
Within each instance field section put value types before reference types. For properties and methods
group public, protected internal, protected, private protected, internal and private, in that order.
Sort names A–Z using ordinal case-insensitive comparison and ordinal tie breaking. Constructors
sort by ascending arity. Keep overloads with the same name and accessibility together in source order.

Use **Organize members of this type** in the IDE or Fix All. The action moves complete declarations,
including attached documentation. It does not reorder enum values or cross partial files. When
preprocessor directives, multiple declarators, unsupported members or initialization and layout
dependencies make an edit risky, the diagnostic remains for manual review. Check serialization and
reflection consumers before applying broad edits. The tool cannot establish arbitrary runtime dependencies.

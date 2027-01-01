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
| AA0101 | The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method | Error, no fix | [AA0101](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0101.md) |
| AA0102 | The TestCaseSource should use nameof operator to specify target | Warning, no fix | [AA0102](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0102.md) |
| AA0103 | The TestCaseAttribute provided too few arguments | Error, no fix | [AA0103](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0103.md) |
| AA0104 | The TestCaseAttribute provided too many arguments | Error, no fix | [AA0104](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0104.md) |
| AA0105 | The type of the value specified via ExpectedResult must match the return type of the method | Error, no fix | [AA0105](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0105.md) |
| AA0106 | ExpectedResult must not be specified when the method returns void | Error, no fix | [AA0106](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0106.md) |
| AA0107 | The method has non-void return type, but no result is expected in ExpectedResult | Error, no fix | [AA0107](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0107.md) |
| AA0108 | Specifying ParallelScope.Self on assembly level has no effect | Warning, no fix | [AA0108](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0108.md) |
| AA0109 | One may not specify ParallelScope.Children on a non-parameterized test method | Error, no fix | [AA0109](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0109.md) |
| AA0110 | One may not specify ParallelScope.Fixtures on a test method | Error, no fix | [AA0110](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0110.md) |
| AA0111 | The TestCaseSource argument does not specify an existing member | Error, no fix | [AA0111](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0111.md) |
| AA0112 | The async test method must have a non-void return type | Error, no fix | [AA0112](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0112.md) |
| AA0113 | The async test method must have a non-generic Task return type when no result is expected | Error, no fix | [AA0113](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0113.md) |
| AA0114 | The async test method must have a Task&lt;T&gt; return type when a result is expected | Error, no fix | [AA0114](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0114.md) |
| AA0115 | The source type does not implement I(Async)Enumerable | Error, no fix | [AA0115](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0115.md) |
| AA0116 | The source type does not have a default constructor | Error, no fix | [AA0116](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0116.md) |
| AA0117 | The specified source is not static | Error, no fix | [AA0117](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0117.md) |
| AA0118 | The number of parameters provided by the TestCaseSource does not match the number of parameters in the target method | Error, no fix | [AA0118](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0118.md) |
| AA0119 | The source specified by the TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable | Error, no fix | [AA0119](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0119.md) |
| AA0120 | The TestCaseSource provides parameters to a source - field or property - that expects no parameters | Error, no fix | [AA0120](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0120.md) |
| AA0121 | The ValueSource should use nameof operator to specify target | Warning, code fix | [AA0121](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0121.md) |
| AA0122 | The specified source is not static | Error, no fix | [AA0122](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0122.md) |
| AA0123 | The target method expects parameters which cannot be supplied by the ValueSource | Error, no fix | [AA0123](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0123.md) |
| AA0124 | The source specified by the ValueSource does not return an I(Async)Enumerable | Error, no fix | [AA0124](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0124.md) |
| AA0125 | The ValueSource argument does not specify an existing member | Error, no fix | [AA0125](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0125.md) |
| AA0126 | The test or setup/teardown method is not public | Error, code fix | [AA0126](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0126.md) |
| AA0127 | The test method has parameters, but no arguments are supplied by attributes | Error, no fix | [AA0127](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0127.md) |
| AA0129 | The number of parameters provided by the TestCaseSource does not match the test method | Error, no fix | [AA0129](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0129.md) |
| AA0130 | The type of parameter provided by the TestCaseSource does not match the test method | Error, no fix | [AA0130](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0130.md) |
| AA0131 | The Values arguments must match the parameter type | Error, no fix | [AA0131](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0131.md) |
| AA0132 | An IDisposable field or property should be disposed in a TearDown method | Error, no fix | [AA0132](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0132.md) |
| AA0133 | The Write methods on TestContext are obsolete | Warning, code fix | [AA0133](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0133.md) |
| AA0134 | Base TestFixtures should be abstract | Warning, code fix | [AA0134](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0134.md) |
| AA0135 | The step parameter to Range cannot be zero | Error, no fix | [AA0135](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0135.md) |
| AA0136 | The value for from must be less than to when step is positive | Error, no fix | [AA0136](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0136.md) |
| AA0137 | The value for from must be greater than to when step is negative | Error, no fix | [AA0137](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0137.md) |
| AA0138 | The type of the attribute values does not match the parameter type | Error, no fix | [AA0138](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0138.md) |
| AA0139 | OneTimeSetUp and OneTimeTearDown methods must be static with InstancePerTestCase | Error, no fix | [AA0139](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0139.md) |

The docs index is [docs/README.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/README.md).

Every rule is semantic (symbols and operations, never a regex over source text) and every rule is configurable through
`.editorconfig`; each page lists its keys.

## Configuration

Every rule declares the default it uses, so an unset key is never the same as a bad one. A value that cannot be read
is not ignored: the rule keeps its default and reports **AA9000** (error) as `Invalid analyzer option <key>: <value>`.

| Key | Kind | Notes |
|-----|------|-------|
| `build_property.IsTestProject` | bool, supplied by MSBuild | Read by `AnalyzerOptionsReader.IsTestProject`; true when the assembly name also ends with `.Tests` or `.Test`. |
| `dotnet_diagnostic.AA0001.severity` … `AA0139.severity` | severity | The standard .editorconfig severity for each rule. |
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
AA0008–AA0010 are reserved for XML documentation (#1212). Generated declarations are skipped.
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

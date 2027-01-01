# Changelog: AnointedAutomation.Analyzers

## 1.3.0

- Add AA0023 (Error): a method with a block body identical to an earlier method's within the same type declaration (all partial parts included) is reported on its name; call the shared implementation or merge the methods. It replaces SonarAnalyzer S4144, and the package ships a global config that sets S4144 to none.
- Add AA0024 (Error): an if, switch, switch expression or conditional branch identical to an earlier branch is reported on its first token; merge the conditions. It replaces SonarAnalyzer S1871, and the package ships a global config that sets S1871 to none.

## 1.2.1

- Internal refactor: move the symbol-type helper into `SymbolTypes` and the `build_property.IsTestProject` key into `AnalyzerPropertyKeys`; no public rule, diagnostic, option or behavior changed.
- The README points at `AnointedAutomation.SolutionChecks` for the AA0020 cross-project duplicate check, which runs once per command-line solution build.
- Note: `1.1.0` was prepared but never published. The `1.1.0` rule set (AA0011 through AA0018) shipped in `1.2.0`, which also adds AA0019, so `1.2.1` is the patch after that release.

## 1.2.0

- Add AA0019 (Error): a method, constructor, local function or delegate with more than 7 parameters is reported unless a same-named overload with at most 7 parameters and at least the same accessibility exists. `aa0019.max_parameters` sets the maximum.
- The package now ships `build/AnointedAutomation.Analyzers.globalconfig` (added as a global analyzer config) that turns SonarAnalyzer S107 off, because AA0019 replaces it.

## 1.1.0

- Add AA0011 through AA0018 and a shared Roslyn action to organize members within a type.
- Reserve AA0008 through AA0010 for documentation rules.

## 1.0.1

- The package Description and the README configuration table name the rules that ship, AA0001 to AA0007 (AA0007 was missing from the Description and from the severity key range).
- A new unit test, `PackageMetadataTests`, fails when the csproj Description rule range or the README rule table no longer matches the diagnostic ids the analyzers in the assembly report, so adding a rule without updating them is caught when the tests run.
- No rule changed behavior.

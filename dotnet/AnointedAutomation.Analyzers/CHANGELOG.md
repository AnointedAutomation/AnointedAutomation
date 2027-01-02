# Changelog: AnointedAutomation.Analyzers

## 1.3.0

- The shipped `build/AnointedAutomation.Analyzers.globalconfig` turns off eight more third-party rules (SonarAnalyzer S1172, S1144, S1481, S1854, S4487; Roslynator RCS1213, RCS1163; Meziantou MA0046) and enables their Microsoft replacements as errors: IDE0060, IDE0051, IDE0052, IDE0059 and CA1003. It also sets `dotnet_code_quality_unused_parameters = all` and `dotnet_code_quality.CA1003.api_surface = all`.
- `build/AnointedAutomation.Analyzers.props` sets `EnforceCodeStyleInBuild` to true so the IDE rules run during a build.
- Add AA0027 (Error): report empty blocks in control statements and standalone nested blocks; catch blocks are left to AA0006. Replaces Sonar S108.
- Add AA0028 (Error): report nested `if` statements that can be merged with `&&`. Replaces Sonar S1066.
- Add AA0029 (Error): report reflection calls that request non-public members or use `Activator.CreateInstance` with `nonPublic: true`. Replaces Sonar S3011.
- Add AA0030 (Error): report comparisons of an unconstrained generic type parameter to `null`. Replaces Sonar S2955.
- Add AA0031 (Error): report `foreach` loops whose body is only an `if` filter over the loop variable. Replaces Sonar S3267.
- The package globalconfig sets S108, S1066, S3011, S2955 and S3267 to `none` for consumers.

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

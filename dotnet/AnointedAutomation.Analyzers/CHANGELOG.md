# Changelog: AnointedAutomation.Analyzers

## 1.3.0

- Implement AA0020 (CognitiveComplexityAnalyzer), AA0021 (NestingDepthAnalyzer), and AA0022 (MethodLengthAnalyzer) replacing Sonar rules S3776, S134, and S138.
- Add corresponding diagnostic descriptors, analyzers, tests, and documentation pages.
- Turn off S3776, S134 and S138 in build/AnointedAutomation.Analyzers.globalconfig.
- The shipped build/AnointedAutomation.Analyzers.globalconfig turns off eight more third-party rules and enables their Microsoft replacements as errors.
- build/AnointedAutomation.Analyzers.props sets EnforceCodeStyleInBuild to true.
- Bump package version to 1.3.0.

## 1.2.1

- Internal refactor: move the symbol-type helper into SymbolTypes and the build_property.IsTestProject key into AnalyzerPropertyKeys; no public rule, diagnostic, option or behavior changed.

## 1.2.0

- Add AA0019.

## 1.1.0

- Add AA0011 through AA0018.

## 1.0.1

- Package metadata fixes.

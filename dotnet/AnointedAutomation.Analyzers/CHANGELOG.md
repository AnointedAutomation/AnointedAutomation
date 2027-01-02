# Changelog: AnointedAutomation.Analyzers

## 1.3.0

- Implement AA0020 (CognitiveComplexityAnalyzer), AA0021 (NestingDepthAnalyzer), and AA0022 (MethodLengthAnalyzer) replacing Sonar rules S3776, S134, and S138.
- Add corresponding diagnostic descriptors, analyzers, tests, and documentation pages.
- Turn off S3776, S134 and S138 in build/AnointedAutomation.Analyzers.globalconfig.
- The shipped build/AnointedAutomation.Analyzers.globalconfig turns off eight more third-party rules and enables their Microsoft replacements as errors.
- build/AnointedAutomation.Analyzers.props sets EnforceCodeStyleInBuild to true so the IDE rules run during a build.
- Bump package version to 1.3.0.
- Add `'AA0020': 'Cognitive'` in the quality report metrics and rename the duplicate check id from AA0020 to AA0035 in SolutionChecks.

## 1.2.1

- Internal refactor.

## 1.2.0

- Add AA0019.

## 1.1.0

- Add AA0011 through AA0018.

## 1.0.1

- Package metadata fixes.

## 1.2.1

- Internal refactor.

## 1.2.0

- Add AA0019.

## 1.1.0

- Add AA0011 through AA0018.

## 1.0.1

- Package metadata fixes.

<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->
# C# compiler quality warnings

All 13 diagnostics have warning severity, except AA0019, which is an error by default. Priority indicates remediation order. Apply to C# builds only. The SDK provides CA rules and IDE0051. Include SonarAnalyzer.CSharp as a private build dependency for S rules.

| ID | Priority | Report when |
|---|---|---|
| CA1502 | High | Cyclomatic complexity exceeds 10 |
| S3776 | High | Cognitive complexity exceeds 15 |
| AA0019 | High | A method, constructor, local function or delegate has more than 7 parameters and no overload with at most 7 (our own rule in AnointedAutomation.Analyzers; replaces S107) |
| S108 | High | A nested block is empty |
| S4144 | High | Methods have identical implementations |
| CA2016 | High | A cancellation token can be forwarded to a called method |
| CA2200 | High | Rethrowing a caught exception resets its stack trace |
| CA1031 | Medium | A catch handles an overly general exception type |
| CA1506 | Medium | A symbol depends on too many distinct types |
| CA1822 | Medium | An instance member can be static |
| IDE0051 | Medium | A private member is unused |
| S125 | Medium | Comments contain disabled code |
| S1192 | Medium | A string literal is repeated often enough to warrant a constant |

Keep jscpd for duplicate blocks of at least 5 lines and 50 tokens. S4144 detects identical method bodies and does not cover every repeated block. For JavaScript and TypeScript use ESLint complexity 10, SonarJS cognitive complexity 15 and max-params 7. These tools run separately from the C# compiler.

## Build policy

Enable the rules for normal builds. Keep TreatWarningsAsErrors enabled, including for existing code. A diagnostic configured at warning severity will appear as an error in the build log and fail compilation. No historical baseline or exemptions. Remediation priority has no effect on compiler severity.

Use the .NET SDK analyzers with EnforceCodeStyleInBuild enabled and SonarAnalyzer.CSharp 10.35.0.4138 with PrivateAssets set to all. Register Compiler.globalconfig as an EditorConfigFiles item and both CodeMetricsConfig.txt and SonarLint.xml as AdditionalFiles. Use CA1502: 10 in CodeMetricsConfig.txt and S3776 threshold and propertyThreshold of 15. Other thresholds use the analyzer defaults. All enabled Sonar defaults also participate in warnings-as-errors. S107 is switched off (`none`): AA0019 replaces it, and AnointedAutomation.Analyzers ships the same setting to every consumer. The 13 rules above are explicitly configured. They are not an exclusive allowlist.

## Severity configuration

```ini
is_global = true
global_level = 150
dotnet_diagnostic.CA1502.severity = warning
dotnet_diagnostic.S3776.severity = warning
dotnet_diagnostic.S107.severity = none
dotnet_diagnostic.S108.severity = warning
dotnet_diagnostic.S4144.severity = warning
dotnet_diagnostic.CA2016.severity = warning
dotnet_diagnostic.CA2200.severity = warning
dotnet_diagnostic.CA1031.severity = warning
dotnet_diagnostic.CA1506.severity = warning
dotnet_diagnostic.CA1822.severity = warning
dotnet_diagnostic.IDE0051.severity = warning
dotnet_diagnostic.S125.severity = warning
dotnet_diagnostic.S1192.severity = warning
```

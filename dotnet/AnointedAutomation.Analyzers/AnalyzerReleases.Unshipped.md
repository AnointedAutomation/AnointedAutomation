; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
AA0001  | AnointedAutomation.Rules | Warning | ExplicitTypeAnalyzer
AA0002  | AnointedAutomation.Rules | Warning | StringEqualityAnalyzer
AA0003  | AnointedAutomation.Rules | Warning | IsPatternComparisonAnalyzer
AA0004  | AnointedAutomation.Rules | Warning | FallbackDefaultAnalyzer
AA0005  | AnointedAutomation.Rules | Warning | CatchMustLogAnalyzer
AA0006  | AnointedAutomation.Rules | Error | EmptyCatchAnalyzer
AA0007  | AnointedAutomation.Rules | Warning | HybridMemberCasingAnalyzer
AA9000  | AnointedAutomation.Rules | Error | Malformed analyzer option, reported by AnalyzerOptionsReader

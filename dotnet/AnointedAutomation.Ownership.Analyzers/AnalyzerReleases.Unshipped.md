; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
AA1000  | AnointedAutomation.Ownership | Error | Invalid ownership configuration
AA1001  | AnointedAutomation.Ownership | Warning | Use after move
AA1004  | AnointedAutomation.Ownership | Warning | Use after release
AA1005  | AnointedAutomation.Ownership | Warning | Double release
AA1008  | AnointedAutomation.Ownership | Warning | Abandoned owner at exit

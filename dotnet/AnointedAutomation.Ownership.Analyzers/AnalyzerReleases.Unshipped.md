; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
AA1000  | AnointedAutomation.Ownership | Error | Invalid ownership configuration
AA1001  | AnointedAutomation.Ownership | Warning | Use after move
AA1006  | AnointedAutomation.Ownership | Warning | Borrow outlives its scope
AA1007  | AnointedAutomation.Ownership | Warning | Unauthorized ownership escape

; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
AA1000  | AnointedAutomation.Ownership | Error | Invalid ownership configuration
AA1001  | AnointedAutomation.Ownership | Warning | Use after move
AA1011  | AnointedAutomation.Ownership | Warning | Untracked alias of an owner or lease
AA1015  | AnointedAutomation.Ownership | Warning | Implicit copy of a linear value

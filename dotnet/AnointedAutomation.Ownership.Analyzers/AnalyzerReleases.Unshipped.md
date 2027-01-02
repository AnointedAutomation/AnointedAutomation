; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
-------|----------|----------|-------
AA1000  | AnointedAutomation.Ownership | Error | Invalid ownership configuration
AA1001  | AnointedAutomation.Ownership | Warning | Use after move
AA1002  | AnointedAutomation.Ownership | Warning | Two write leases
AA1003  | AnointedAutomation.Ownership | Warning | Read and write overlap
AA1010  | AnointedAutomation.Ownership | Warning | Write through read lease
AA1014  | AnointedAutomation.Ownership | Warning | Release during lease

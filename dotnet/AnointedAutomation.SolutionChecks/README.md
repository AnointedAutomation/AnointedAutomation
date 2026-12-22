# AnointedAutomation.SolutionChecks

Jesus is King ✝️

AA0020 finds repeated C# declarations in different projects of a solution. The command uses the installed .NET 10 SDK to evaluate the MSBuild project graph and reads its C# Compile items. It only needs to run once per solution. Existing Roslyn rules continue to run inside each project.

## Build and run

From the repository root, build the scanner and check the repository baseline.

```sh
dotnet build dotnet/AnointedAutomation.SolutionChecks -c Release
dotnet msbuild dotnet/AnointedAutomation.sln -t:CheckSolutionDuplicates -p:Configuration=Release
```

The solution imports [Directory.Solution.targets](../Directory.Solution.targets) for command-line Build and Rebuild. Individual project builds and IDE builds that bypass the solution targets do not run this check. For a separate repository, install the packed tool and run `aa-solution MySolution.sln Release` as a build step. Only run it on trusted projects. MSBuild evaluates project imports.

## Detection

* Methods and classes require at least 60 syntax tokens. Methods ignore their name and normalize parameter and local symbols using Roslyn. Calls, literal values, attributes and declared types still matter. Class declarations use exact tokens.
* Enums and const field declarations use exact tokens without a size threshold. Whitespace and comments do not contribute to any fingerprint.
* The scanner compares different projects and different source files. It skips generated headers and files ending in .g.cs, .generated.cs or .designer.cs. It reads evaluated source items, excluding compiler-generated trees and items added only during build targets.
* The check matches whole declarations. It does not prove semantic equivalence or detect arbitrary copied fragments. Each syntax tree is bound in isolation. Preprocessor symbols come from the evaluated DefineConstants property.

## Existing duplicates

The optional third argument names a baseline file. Without it, the tool reports every match. Standard error contains both locations and standard output contains one baseline entry per matching declaration. Exit code 0 means clean, 1 means new duplicates, and invalid invocation or scan failure returns a nonzero status.

```sh
dotnet dotnet/AnointedAutomation.SolutionChecks/bin/Release/net10.0/AnointedAutomation.SolutionChecks.dll dotnet/AnointedAutomation.sln Release > proposed-baseline.txt
```

Review matches before accepting exceptions. A baseline entry records a fingerprint, project, file and member. Moving lines leaves it valid. Adding another copy consumes a separate entry. Remove obsolete entries when consolidating shared code. The solution build never refreshes its own baseline.

## Test

Run `python3 dotnet/quality/test_solution_checks.py` after building Release. The test creates a temporary solution, builds it through the real target, and checks diagnostics and exit codes for copied and distinct declarations. The scanner unit tests run with `dotnet test AnointedAutomation.SolutionChecks.Tests`.

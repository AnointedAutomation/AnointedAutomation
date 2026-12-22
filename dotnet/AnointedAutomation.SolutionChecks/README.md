# AnointedAutomation.SolutionChecks

Jesus is King ✝️

AA0020 finds repeated C# declarations within and across projects of a solution. The command uses the installed .NET 10 SDK to evaluate the MSBuild project graph and reads its C# Compile items. It only needs to run once per solution. Existing Roslyn rules continue to run inside each project.

## Build and run

From the repository root, build the scanner and check the solution.

```sh
dotnet build dotnet/AnointedAutomation.SolutionChecks -c Release
dotnet msbuild dotnet/AnointedAutomation.sln -t:CheckSolutionDuplicates -p:Configuration=Release
```

The solution imports [Directory.Solution.targets](../Directory.Solution.targets) for command-line Build and Rebuild. Individual project builds and IDE builds that bypass the solution targets do not run this check. For a separate repository, install the packed tool and run `aa-solution MySolution.sln Release` as a build step. Only run it on trusted projects. MSBuild evaluates project imports.

## Detection

* Methods require 40 syntax tokens. The scanner also compares windows of four consecutive statements containing at least 80 tokens. Roslyn normalizes method declaration names, parameters and local symbols. Calls, literal values, attributes and declared types still matter.
* Classes, structs and records require 60 tokens for exact comparisons. The scanner also compares property-only types with at least two properties and empty positional types with at least two parameters, ignoring the type name and token threshold.
* Enums and const field declarations use exact tokens without a size threshold. Whitespace and comments do not contribute to any fingerprint.
* The scanner compares distinct offsets, including copies in a single file. A linked file counts once at each offset. It skips generated headers and files ending in .g.cs, .generated.cs or .designer.cs. It reads evaluated source items, excluding compiler-generated trees and items added only during build targets.
* The check matches declarations and consecutive statement windows inside method bodies. Overlapping windows produce one diagnostic per region. It does not prove semantic equivalence or detect arbitrary copied fragments. Each syntax tree is bound in isolation. Preprocessor symbols come from the evaluated DefineConstants property.

## Enforcement

Every match emits an AA0020 error with both source locations. The scanner reports the number of duplicate declarations, returns 1 for duplicates and 0 for a clean scan. Invalid invocations and evaluation failures also return a nonzero status. There is no exception list. Move intentional shared code to one implementation, using a package named for the feature, such as `AnointedAutomation.WebCrawling` for the crawler catalog.

## GitHub enforcement

The Solution duplicates workflow runs on pushes, pull requests and merge groups without path filters. The job named `AA0020 solution duplicates` tests the scanner and checks the solution in Release. To require it before merging into develop or master, import [.github/rulesets/solution-duplicates.json](../../.github/rulesets/solution-duplicates.json) under repository Settings → Rules → Rulesets. The ruleset must be active on GitHub. Committing the JSON alone does not enforce it.

## Test

Run `dotnet test dotnet/AnointedAutomation.SolutionChecks.Tests -c Release` from the repository root for the xUnit tests.

Run `python3 dotnet/quality/test_solution_checks.py` after building Release. The test creates a temporary solution, builds it through the real target, and checks diagnostics and exit codes for copied and distinct declarations.

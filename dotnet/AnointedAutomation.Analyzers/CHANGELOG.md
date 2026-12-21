# Changelog: AnointedAutomation.Analyzers

## 1.1.0

- Add AA0011 through AA0018 and a shared Roslyn action to organize members within a type.
- Reserve AA0008 through AA0010 for documentation rules.

## 1.0.1

- The package Description and the README configuration table name the rules that ship, AA0001 to AA0007 (AA0007 was missing from the Description and from the severity key range).
- A new unit test, `PackageMetadataTests`, fails when the csproj Description rule range or the README rule table no longer matches the diagnostic ids the analyzers in the assembly report, so adding a rule without updating them is caught when the tests run.
- No rule changed behavior.

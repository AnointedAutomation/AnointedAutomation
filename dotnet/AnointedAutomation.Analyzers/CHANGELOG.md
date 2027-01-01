# Changelog: AnointedAutomation.Analyzers

## 1.2.2 (unreleased)

- Add AA0008 (DocCommentMissing), AA0009 (DocCommentBlank) and AA0010 (DocCommentIncomplete) analyzers for complete XML doc comment validation.
- AA0008 to AA0010 read `///` comments with or without `GenerateDocumentationFile`, through the public `DocCommentInspector`.
- Add `DocCommentInspector.RequiredTags`, the tags a declaration's doc comment must carry.
- Add code fixes for AA0008 (insert an empty XML doc skeleton) and AA0010 (repair the tag set), both with Fix All, and the public `DocCommentSkeleton` that writes the layout.
- `DocCommentSkeleton.Insertion` is public, so `anointed-docfill fill` writes comments with the same code.

## 1.2.1

- Internal refactor: move the symbol-type helper into `SymbolTypes` and the `build_property.IsTestProject` key into `AnalyzerPropertyKeys`; no public rule, diagnostic, option or behavior changed.
- The README points at `AnointedAutomation.SolutionChecks` for the AA0020 cross-project duplicate check, which runs once per command-line solution build.
- Note: `1.1.0` was prepared but never published. The `1.1.0` rule set (AA0011 through AA0018) shipped in `1.2.0`, which also adds AA0019, so `1.2.1` is the patch after that release.

## 1.2.0

- Add AA0019 (Error): a method, constructor, local function or delegate with more than 7 parameters is reported unless a same-named overload with at most 7 parameters and at least the same accessibility exists. `aa0019.max_parameters` sets the maximum.
- The package now ships `build/AnointedAutomation.Analyzers.globalconfig` (added as a global analyzer config) that turns SonarAnalyzer S107 off, because AA0019 replaces it.

## 1.1.0

- Add AA0011 through AA0018 and a shared Roslyn action to organize members within a type.
- Reserve AA0008 through AA0010 for documentation rules.

## 1.0.1

- The package Description and the README configuration table name the rules that ship, AA0001 to AA0007 (AA0007 was missing from the Description and from the severity key range).
- A new unit test, `PackageMetadataTests`, fails when the csproj Description rule range or the README rule table no longer matches the diagnostic ids the analyzers in the assembly report, so adding a rule without updating them is caught when the tests run.
- No rule changed behavior.

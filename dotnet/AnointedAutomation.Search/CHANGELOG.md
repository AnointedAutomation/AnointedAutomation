# Changelog: AnointedAutomation.Search

## 2.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). The public API is now annotated, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors. Search behaviour is unchanged.

- The getters passed to `SearchSchema.AddText` (`Func<TDocument, string?>`), `AddTextList` and `AddKeyword` (`Func<TDocument, IEnumerable<string?>?>`) may return null, as they always could: a null value or a null list is skipped. `TextFieldDefinition<TDocument>.Values` has the same nullable type.
- `QueryClause.Fields` and the `fields` argument of the `TermClause`, `PhraseClause` and `FuzzyClause` constructors are `IReadOnlyList<string>?` (null searches every text field).
- `FastFieldFilter.Keywords` is `IReadOnlyList<string>?` (null for range filters) and `FastFieldColumn.Ordinal` takes `string?` (null is never an ordinal, it returns -1).
- `SearchHit<TDocument>.Document` and `SearchResult<TDocument>.Hits` are `required`: an object initializer that builds them must set both.

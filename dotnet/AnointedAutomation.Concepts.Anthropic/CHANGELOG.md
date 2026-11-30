# Changelog: AnointedAutomation.Concepts.Anthropic

## 3.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before), against AnointedAutomation.Concepts 4.0.0. Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

- `AnthropicLanguageModelOptions.ApiKey` and `Model` are `string?`: they are null until configuration binds them, and `Problems()` reports a missing value. The new `IsValid` property (annotated so a true result means `ApiKey` and `Model` are set) and `ThrowIfInvalid()` let callers read them without a null check afterwards.
- `AnthropicConfigurationException(string message, Exception? inner)`: the inner exception is null for a local validation failure.
- A reply schema that is the JSON literal `null` now throws `ArgumentException` (before it ended in a `NullReferenceException`).

# Changelog: AnointedAutomation.Objects.API

## 2.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before) and no warnings.

- `CustomFormFile`: `new CustomFormFile(fileName, null)` now throws `ArgumentNullException` (it used to become an empty array); setting `Content` or `FileName` to null throws `ArgumentNullException` (it used to fail later with `NullReferenceException`); the parameterless constructor starts with an empty `FileName` and empty `Content`; `CopyTo` and `CopyToAsync` throw `ArgumentNullException` for a null target.
- `GraphQlError.Path`, `GraphQlError.Extensions` and `GraphQlResult.FirstError` are annotated nullable; `GraphQlEnvelope.Read(string?)` and the `mutationField` parameters accept null as before.
- Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

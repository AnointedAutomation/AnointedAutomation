# AnointedAutomation.Forms

Jesus is King ✝️

Pure, in-memory form schemas and validation with no dependencies. Callers define a form schema (text, number, boolean, date and choice fields with constraints) and validate a JSON submission against it, getting every failure as a field id plus a machine-readable error code.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Forms.svg)](https://www.nuget.org/packages/AnointedAutomation.Forms) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Forms.svg)](https://www.nuget.org/packages/AnointedAutomation.Forms)

## Installation

```bash
dotnet add package AnointedAutomation.Forms
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System.Text.Json.Nodes;
using AnointedAutomation.Forms;

FormField name = FormField.Text("contact.name", required: true, minLength: 2, maxLength: 100);
FormField age = FormField.Number("contact.age", required: false, min: 0, max: 150);
FormField subscribed = FormField.Boolean("contact.subscribed", required: false);
FormField date = FormField.Date("contact.born", required: false, min: new DateOnly(1900, 1, 1), max: DateOnly.FromDateTime(DateTime.UtcNow));
FormField color = FormField.Choice("contact.color", required: false, new[] { "red", "green", "blue" });

FormSchema schema = FormSchema.Create("contact", new[] { name, age, subscribed, date, color });

JsonObject submission = new()
{
    ["contact"] = new JsonObject
    {
        ["name"] = "A",
        ["age"] = 200,
        ["color"] = "purple"
    }
};

FormValidationResult result = FormValidator.Validate(schema, submission);
// result.IsValid is false
// result.Errors:
//   contact.name -> too-short
//   contact.age -> above-max
//   contact.color -> invalid-choice
```

## API overview

Namespace: `AnointedAutomation.Forms`.

| Type | Kind | Purpose |
|---|---|---|
| `FieldKind` | enum | `Text`, `Number`, `Boolean`, `Date`, `Choice`. |
| `FormField` | sealed class | One field definition: `string Id`, `FieldKind Kind`, `bool Required` plus kind-specific bounds. Built with the `Text`, `Number`, `Boolean`, `Date` and `Choice` factories. |
| `FormSchema` | sealed class | `string FormId` and `IReadOnlyList<FormField> Fields`. Built with `FormSchema.Create(formId, fields)`. |
| `FormValidator` | static class | `FormValidationResult Validate(FormSchema schema, JsonObject submission)` validates a submission and returns every failure. |
| `FormValidationResult` | sealed class | `bool IsValid` and `IReadOnlyList<FieldError> Errors`. |
| `FieldError` | sealed class | `string FieldId` and `string Code`. |
| `FormErrorCodes` | static class | Public error code constants: `required`, `type`, `too-short`, `too-long`, `below-min`, `above-max`, `invalid-choice`, `invalid-date`, `unknown-field`. |
| `FormSchemaException` | exception | `IReadOnlyList<string> Problems` describing why a schema could not be created. |

## Failure behavior

- A value the caller did not supply (JSON `null` or absent) is `null` (unknown), never `0` or an invented default; `false` and `0` are supplied values.
- Required missing fields yield `required`.
- A wrong JSON type yields `type` and is the only error for that field.
- A date that does not parse as `yyyy-MM-dd` yields `invalid-date` and is the only error for that field.
- Otherwise every applicable constraint error is returned: `too-short` / `too-long` for text, `below-min` / `above-max` for numbers and dates, `invalid-choice` for choices.
- Unknown fields (leaf paths that are not field ids and not parents of one) yield `unknown-field` with the path.
- Errors are ordered by schema field order, then unknown fields in document order.
- Schema creation rejects duplicate ids, an id that is a parent path of another field, `min > max`, negative lengths, empty or duplicate choices, and blank or badly segmented ids, throwing `FormSchemaException` with all problems.

## Release notes

### 1.0.0

- Initial release: `FormSchema`, `FormField`, `FormValidator`, `FormValidationResult`, `FieldError`, `FormErrorCodes`, `FieldKind` and `FormSchemaException`.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

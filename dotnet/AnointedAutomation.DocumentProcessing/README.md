# AnointedAutomation.DocumentProcessing
Jesus is King ✝️


Offline plain-text document parsing with no dependencies: numbered lines, blank-line separated sections, labeled field extraction with caller converters, and typed findings for missing, duplicate and invalid fields.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.DocumentProcessing`.

## Installation

```bash
dotnet add package AnointedAutomation.DocumentProcessing
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using AnointedAutomation.DocumentProcessing;

string text = @"Name: John Doe
Age: 30

Email: john@example.com
Phone: 555-1234";

TextDocument document = TextDocument.Parse(text);

List<FieldDefinition> fields = new List<FieldDefinition>
{
    new FieldDefinition("name", "Name", true, new TextConverter()),
    new FieldDefinition("age", "Age", true, new DecimalConverter()),
    new FieldDefinition("email", "Email", false, new TextConverter()),
    new FieldDefinition("phone", "Phone", false, new TextConverter())
};

ExtractionResult result = FieldExtractor.Extract(document, fields);

foreach (ExtractedField field in result.Fields)
{
    Console.WriteLine($"{field.FieldName}: {field.Value} (line {field.LineNumber})");
}

foreach (ExtractionProblem problem in result.Problems)
{
    Console.WriteLine($"Problem: {problem.FieldName} - {problem.Code} (lines: {string.Join(", ", problem.LineNumbers)})");
}
```

The parser handles `\r\n`, `\n` and `\r` line endings. Blank lines (empty or whitespace only) separate sections. Leading and trailing blank lines create no section.

## API overview

Namespace: `AnointedAutomation.DocumentProcessing`.

| Type | Kind | Purpose |
|---|---|---|
| `TextDocument` | sealed class | A parsed plain-text document with numbered `Lines` and blank-line separated `Sections`; `Parse(string)` and `Parse(Stream, Encoding)` build one. |
| `DocumentLine` | sealed class | One line: its 1-based `LineNumber` and its `Text` without the line break. |
| `DocumentSection` | sealed class | One run of non-blank lines between blank lines, with its 0-based `Index` and `Lines`. |
| `FieldExtractor` | static class | `Extract(document, fields)` matches labeled lines and returns an `ExtractionResult`. |
| `FieldDefinition` | sealed class | One field to extract: `FieldName`, `Label`, `Required` and its `IFieldConverter`. |
| `IFieldConverter` | interface | `Convert(text)` turns a field's raw text into a typed `ConversionResult`; implement it for any type. |
| `TextConverter` | sealed class | Returns the field text unchanged as a string. |
| `DecimalConverter` | sealed class | Parses a decimal number with the invariant culture. |
| `DateConverter` | sealed class | Parses a date with one exact format and the invariant culture (e.g. `yyyy-MM-dd`). |
| `ConversionResult` | sealed class | The outcome of a conversion: `Success(value)` or `Failure(message)`. |
| `ExtractionResult` | sealed class | The extracted `Fields` in definition order and the `Problems` found. |
| `ExtractedField` | sealed class | One extracted field: `FieldName`, `Value`, `RawText` and `LineNumber`. |
| `ExtractionProblem` | sealed class | One problem found: `FieldName`, `Code` (`missing-required`, `duplicate-label` or `invalid-value`) and `LineNumbers`. |

## TextDocument

`TextDocument.Parse(text)` returns a document with:

- `Lines`: every line in original order, numbered from 1, with the line text (without the line break).
- `Sections`: runs of non-blank lines between blank lines, in document order, each with its 0-based index and lines.

```csharp
TextDocument doc = TextDocument.Parse("Line 1\nLine 2\n\nLine 3");
Console.WriteLine(doc.Lines.Count);       // 3 (the blank line is a line)
Console.WriteLine(doc.Sections.Count);    // 2
Console.WriteLine(doc.Sections[0].Lines.Count); // 2
Console.WriteLine(doc.Sections[1].Lines.Count); // 1
```

## Field extraction

`FieldExtractor.Extract(document, fields)` matches lines whose text, after leading whitespace, starts with `label + ":"` (ordinal, case-sensitive). The value is the rest of the line trimmed. A field definition carries:

- `FieldName`: the name used in the result.
- `Label`: the line prefix before the colon.
- `Required`: when true, a missing label produces a `missing-required` problem.
- `Converter`: an `IFieldConverter` that turns the raw text into a typed value.

Problems do not stop other fields from being extracted. The result contains:

- `Fields`: extracted fields in definition order (fields with problems are not here).
- `Problems`: every problem found, in definition order.

Problem codes:

| Code | When |
|---|---|
| `missing-required` | A required field's label was not found. |
| `duplicate-label` | More than one line matches the label. |
| `invalid-value` | The converter failed on the matched line's text. |

## Built-in converters

| Converter | Parses |
|---|---|
| `TextConverter` | The trimmed text as a string (always succeeds). |
| `DecimalConverter` | A decimal number with the invariant culture. |
| `DateConverter` | A date with an exact format and the invariant culture (e.g. `yyyy-MM-dd`). |

```csharp
using AnointedAutomation.DocumentProcessing;

List<FieldDefinition> fields = new List<FieldDefinition>
{
    new FieldDefinition("name", "Name", true, new TextConverter()),
    new FieldDefinition("age", "Age", true, new DecimalConverter()),
    new FieldDefinition("birthDate", "BirthDate", true, new DateConverter("yyyy-MM-dd")),
    new FieldDefinition("notes", "Notes", false, new TextConverter())
};
```

## Custom converters

Implement `IFieldConverter` to parse any type:

```csharp
using AnointedAutomation.DocumentProcessing;

public sealed class IntConverter : IFieldConverter
{
    public ConversionResult Convert(string text)
    {
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            return ConversionResult.Success(value);
        }
        return ConversionResult.Failure("The value is not an integer: " + text + ".");
    }
}
```

`ConversionResult.Success(value)` requires a non-null value. `ConversionResult.Failure(message)` requires a non-empty message.

## Stream parsing

```csharp
using System.IO;
using System.Text;
using AnointedAutomation.DocumentProcessing;

TextDocument doc = TextDocument.Parse(stream, Encoding.UTF8);
```

The stream is read to its end and is never disposed; the caller owns it.

## Failure behavior

- `TextDocument.Parse(null)` throws `ArgumentNullException`.
- `FieldExtractor.Extract(null, ...)` or `FieldExtractor.Extract(..., null)` throws `ArgumentNullException`.
- A null field definition in the list throws `ArgumentNullException`.
- Duplicate field names or labels in the definition list throw `ArgumentException`.
- A converter that succeeds with a null value throws `InvalidOperationException` (this is a converter bug).
- Problems in the document data (missing, duplicate, invalid) are returned in `ExtractionResult.Problems` and never thrown.

## Release notes

### 1.0.0

First release. Includes `TextDocument`, `FieldExtractor`, `TextConverter`, `DecimalConverter`, `DateConverter`, and the result and problem types.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.DocumentProcessing

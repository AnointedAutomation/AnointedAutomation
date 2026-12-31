// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// Extracts labeled fields from a parsed document with caller definitions and converters.
    /// </summary>
    public static class FieldExtractor
    {
        /// <summary>
        /// Extracts the defined fields from the document. A field matches a line whose text, after leading whitespace,
        /// starts with <c>label + ":"</c> (ordinal, case-sensitive); the value is the rest of the line trimmed.
        /// Problems in the document data are returned in <see cref="ExtractionResult.Problems"/> and do not stop other
        /// fields from being extracted.
        /// </summary>
        /// <param name="document">The parsed document to read.</param>
        /// <param name="fields">The fields to extract. Field names and labels must be unique.</param>
        /// <returns>The extracted fields and every problem found.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="document"/>, <paramref name="fields"/> or an entry of <paramref name="fields"/> is null.</exception>
        /// <exception cref="ArgumentException">Two definitions have the same field name or the same label.</exception>
        public static ExtractionResult Extract(TextDocument document, IReadOnlyList<FieldDefinition> fields)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            ValidateDefinitions(fields);

            List<ExtractedField> extractedFields = new List<ExtractedField>();
            List<ExtractionProblem> problems = new List<ExtractionProblem>();
            foreach (FieldDefinition definition in fields)
            {
                ExtractField(document, definition, extractedFields, problems);
            }

            return new ExtractionResult(extractedFields.AsReadOnly(), problems.AsReadOnly());
        }

        /// <summary>Extracts one labelled field, recording a problem when it is missing, repeated or cannot be converted.</summary>
        /// <param name="document">The document to search.</param>
        /// <param name="definition">The field to look for.</param>
        /// <param name="extractedFields">Receives the extracted value.</param>
        /// <param name="problems">Receives the extraction problems.</param>
        private static void ExtractField(
            TextDocument document,
            FieldDefinition definition,
            List<ExtractedField> extractedFields,
            List<ExtractionProblem> problems)
        {
            string prefix = definition.Label + ":";
            List<DocumentLine> matches = document.Lines
                .Where(line => MatchesLabel(line.Text, prefix))
                .ToList();

            if (matches.Count == 0)
            {
                if (definition.Required)
                {
                    problems.Add(new ExtractionProblem(
                        definition.FieldName,
                        "missing-required",
                        new int[0]));
                }

                return;
            }

            if (matches.Count > 1)
            {
                List<int> duplicateLineNumbers = new List<int>();
                foreach (DocumentLine match in matches)
                {
                    duplicateLineNumbers.Add(match.LineNumber);
                }

                problems.Add(new ExtractionProblem(
                    definition.FieldName,
                    "duplicate-label",
                    duplicateLineNumbers.AsReadOnly()));
                return;
            }

            DocumentLine matchedLine = matches[0];
            string rawText = ValueAfterLabel(matchedLine.Text, prefix);
            ConversionResult conversion = definition.Converter.Convert(rawText);
            if (!conversion.Succeeded)
            {
                problems.Add(new ExtractionProblem(
                    definition.FieldName,
                    "invalid-value",
                    new int[] { matchedLine.LineNumber }.AsReadOnly()));
                return;
            }

            if (conversion.Value == null)
            {
                throw new InvalidOperationException(
                    "The converter for field '" + definition.FieldName + "' succeeded with a null value.");
            }

            extractedFields.Add(new ExtractedField(
                definition.FieldName,
                conversion.Value,
                rawText,
                matchedLine.LineNumber));
        }

        /// <summary>Decides whether a line starts with a label, ignoring leading whitespace.</summary>
        /// <param name="lineText">The line to check.</param>
        /// <param name="prefix">The label followed by its colon.</param>
        /// <returns>True when the line starts with the label.</returns>
        private static bool MatchesLabel(string lineText, string prefix)
        {
            string trimmedStart = lineText.TrimStart();
            return trimmedStart.StartsWith(prefix, StringComparison.Ordinal);
        }

        /// <summary>Rejects a definition list that is null, holds a null, or repeats a field name or label.</summary>
        /// <param name="fields">The field definitions to check.</param>
        private static void ValidateDefinitions(IReadOnlyList<FieldDefinition> fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            HashSet<string> seenFieldNames = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> seenLabels = new HashSet<string>(StringComparer.Ordinal);
            foreach (FieldDefinition definition in fields)
            {
                if (definition == null)
                {
                    throw new ArgumentNullException(nameof(fields), "A field definition must not be null.");
                }

                if (!seenFieldNames.Add(definition.FieldName))
                {
                    throw new ArgumentException(
                        "The field name '" + definition.FieldName + "' is defined more than once.",
                        nameof(fields));
                }

                if (!seenLabels.Add(definition.Label))
                {
                    throw new ArgumentException(
                        "The label '" + definition.Label + "' is defined more than once.",
                        nameof(fields));
                }
            }
        }

        /// <summary>Gets the trimmed text that follows the label on a line.</summary>
        /// <param name="lineText">The line that starts with the label.</param>
        /// <param name="prefix">The label followed by its colon.</param>
        /// <returns>The value text.</returns>
        private static string ValueAfterLabel(string lineText, string prefix)
        {
            string trimmedStart = lineText.TrimStart();
            return trimmedStart.Substring(prefix.Length).Trim();
        }
    }
}

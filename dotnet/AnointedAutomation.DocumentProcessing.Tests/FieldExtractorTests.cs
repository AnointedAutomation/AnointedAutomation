// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DocumentProcessing.Tests
{
    /// <summary>
    /// Unit tests for FieldExtractor: label matching, required, duplicate, invalid and converter behavior.
    /// </summary>
    public class FieldExtractorTests
    {

        /// <summary>
        /// Proves that case-sensitive matching works (lowercase label does not match uppercase).
        /// </summary>
        [Fact]
        public void Extract_CaseSensitive_NoMatch()
        {
            TextDocument doc = Parse("name: John Doe");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("missing-required", result.Problems[0].Code);
        }

        /// <summary>
        /// Proves that a converter succeeding with null throws ArgumentNullException from ConversionResult.Success.
        /// </summary>
        [Fact]
        public void Extract_ConverterReturnsNull_Throws()
        {
            TextDocument doc = Parse("Value: something");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("value", "Value", true, new NullConverter())
            };

            Assert.Throws<ArgumentNullException>(() => FieldExtractor.Extract(doc, fields));
        }

        /// <summary>
        /// Proves that DateConverter parses a valid date with exact format.
        /// </summary>
        [Fact]
        public void Extract_DateConverter_ParsesValid()
        {
            TextDocument doc = Parse("BirthDate: 1990-05-15");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("birthDate", "BirthDate", true, new DateConverter("yyyy-MM-dd"))
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal(new DateOnly(1990, 5, 15), result.Fields[0].Value);
            Assert.IsType<DateOnly>(result.Fields[0].Value);
        }

        /// <summary>
        /// Proves that DateConverter fails on wrong format.
        /// </summary>
        [Fact]
        public void Extract_DateConverter_WrongFormat_ProducesProblem()
        {
            TextDocument doc = Parse("BirthDate: 05/15/1990");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("birthDate", "BirthDate", true, new DateConverter("yyyy-MM-dd"))
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("invalid-value", result.Problems[0].Code);
        }

        /// <summary>
        /// Proves that DecimalConverter parses a valid decimal.
        /// </summary>
        [Fact]
        public void Extract_DecimalConverter_ParsesValid()
        {
            TextDocument doc = Parse("Price: 123.45");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("price", "Price", true, new DecimalConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal(123.45m, result.Fields[0].Value);
            Assert.IsType<decimal>(result.Fields[0].Value);
        }

        /// <summary>
        /// Proves that duplicate field names or duplicate labels in definitions throw ArgumentException.
        /// </summary>
        [Fact]
        public void Extract_DuplicateDefinitions_Throws()
        {
            TextDocument doc = Parse("Name: John");
            List<FieldDefinition> duplicateNames = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("name", "Other", true, new TextConverter())
            };
            List<FieldDefinition> duplicateLabels = new List<FieldDefinition>
            {
                new FieldDefinition("name1", "Name", true, new TextConverter()),
                new FieldDefinition("name2", "Name", true, new TextConverter())
            };

            Assert.Throws<ArgumentException>(() => FieldExtractor.Extract(doc, duplicateNames));
            Assert.Throws<ArgumentException>(() => FieldExtractor.Extract(doc, duplicateLabels));
        }

        /// <summary>
        /// Proves that duplicate field names in definitions throw ArgumentException.
        /// </summary>
        [Fact]
        public void Extract_DuplicateFieldName_Throws()
        {
            TextDocument doc = Parse("Name: John");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("name", "Other", true, new TextConverter())
            };

            Assert.Throws<ArgumentException>(() => FieldExtractor.Extract(doc, fields));
        }

        /// <summary>
        /// Proves that a duplicate label produces a problem with both line numbers.
        /// </summary>
        [Fact]
        public void Extract_DuplicateLabel_ProblemWithBothLines()
        {
            TextDocument doc = Parse("Name: John\nAge: 30\nName: Jane");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("age", "Age", true, new DecimalConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal("age", result.Fields[0].FieldName);
            Assert.Single(result.Problems);
            Assert.Equal("duplicate-label", result.Problems[0].Code);
            Assert.Equal("name", result.Problems[0].FieldName);
            Assert.Equal(new int[] { 1, 3 }, result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that duplicate labels produce a duplicate-label problem.
        /// </summary>
        [Fact]
        public void Extract_DuplicateLabel_ProducesProblem()
        {
            TextDocument doc = Parse("Name: John\nName: Jane");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("duplicate-label", result.Problems[0].Code);
            Assert.Equal("name", result.Problems[0].FieldName);
            Assert.Equal(new int[] { 1, 2 }, result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that duplicate labels in definitions throw ArgumentException.
        /// </summary>
        [Fact]
        public void Extract_DuplicateLabel_Throws()
        {
            TextDocument doc = Parse("Name: John");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name1", "Name", true, new TextConverter()),
                new FieldDefinition("name2", "Name", true, new TextConverter())
            };

            Assert.Throws<ArgumentException>(() => FieldExtractor.Extract(doc, fields));
        }

        /// <summary>
        /// Proves that a field with a problem is not in the Fields list.
        /// </summary>
        [Fact]
        public void Extract_FieldWithProblem_NotInFields()
        {
            TextDocument doc = Parse("Age: not-a-number");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("age", "Age", true, new DecimalConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
        }

        /// <summary>
        /// Proves that an invalid decimal value produces an invalid-value problem with the correct line number.
        /// </summary>
        [Fact]
        public void Extract_InvalidDecimal_InvalidValueWithLine()
        {
            TextDocument doc = Parse("Name: John\nAge: not-a-number\nEmail: john@example.com");
            List<FieldDefinition> fields = ContactFields();

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Equal(2, result.Fields.Count);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("email", result.Fields[1].FieldName);
            Assert.Single(result.Problems);
            Assert.Equal("invalid-value", result.Problems[0].Code);
            Assert.Equal("age", result.Problems[0].FieldName);
            Assert.Equal(new int[] { 2 }, result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that invalid converter output produces an invalid-value problem.
        /// </summary>
        [Fact]
        public void Extract_InvalidValue_ProducesProblem()
        {
            TextDocument doc = Parse("Age: not-a-number");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("age", "Age", true, new DecimalConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("invalid-value", result.Problems[0].Code);
            Assert.Equal("age", result.Problems[0].FieldName);
            Assert.Equal(new int[] { 1 }, result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that several labeled fields are extracted with their values and original line numbers in one document.
        /// </summary>
        [Fact]
        public void Extract_LabeledFields_ReturnsValuesWithLineNumbers()
        {
            TextDocument doc = Parse("Name: John Doe\nAge: 30\n\nEmail: john@example.com");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("age", "Age", true, new DecimalConverter()),
                new FieldDefinition("email", "Email", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Equal(3, result.Fields.Count);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("John Doe", result.Fields[0].Value);
            Assert.Equal(1, result.Fields[0].LineNumber);
            Assert.Equal("age", result.Fields[1].FieldName);
            Assert.Equal(30m, result.Fields[1].Value);
            Assert.Equal(2, result.Fields[1].LineNumber);
            Assert.Equal("email", result.Fields[2].FieldName);
            Assert.Equal("john@example.com", result.Fields[2].Value);
            Assert.Equal(4, result.Fields[2].LineNumber);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves that a label not at line start (after text) does not match.
        /// </summary>
        [Fact]
        public void Extract_LabelNotAtStart_NoMatch()
        {
            TextDocument doc = Parse("FullName: John Doe");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("missing-required", result.Problems[0].Code);
        }

        /// <summary>
        /// Proves that the label must be followed by colon.
        /// </summary>
        [Fact]
        public void Extract_LabelWithoutColon_NoMatch()
        {
            TextDocument doc = Parse("Name John Doe");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("missing-required", result.Problems[0].Code);
        }

        /// <summary>
        /// Proves that leading whitespace before the label is ignored.
        /// </summary>
        [Fact]
        public void Extract_LeadingWhitespace_Ignored()
        {
            TextDocument doc = Parse("   Name: John Doe");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal("John Doe", result.Fields[0].Value);
        }

        /// <summary>
        /// Proves that a missing required field produces a problem but other fields are still extracted.
        /// </summary>
        [Fact]
        public void Extract_MissingRequired_ProblemOthersStillExtracted()
        {
            TextDocument doc = Parse("Name: John\nEmail: john@example.com");
            List<FieldDefinition> fields = ContactFields();

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Equal(2, result.Fields.Count);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("email", result.Fields[1].FieldName);
            Assert.Single(result.Problems);
            Assert.Equal("missing-required", result.Problems[0].Code);
            Assert.Equal("age", result.Problems[0].FieldName);
            Assert.Empty(result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that multiple fields are extracted in definition order.
        /// </summary>
        [Fact]
        public void Extract_MultipleFields_DefinitionOrder()
        {
            TextDocument doc = Parse("Name: John\nAge: 30\nEmail: john@example.com");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("age", "Age", true, new DecimalConverter()),
                new FieldDefinition("email", "Email", false, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Equal(3, result.Fields.Count);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("age", result.Fields[1].FieldName);
            Assert.Equal("email", result.Fields[2].FieldName);
        }

        /// <summary>
        /// Proves that problems are reported in definition order.
        /// </summary>
        [Fact]
        public void Extract_MultipleProblems_DefinitionOrder()
        {
            TextDocument doc = Parse("Name: John\nAge: not-a-number");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("age", "Age", true, new DecimalConverter()),
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Single(result.Problems);
            Assert.Equal("age", result.Problems[0].FieldName);
        }

        /// <summary>
        /// Proves that a non-required missing field produces no field and no problem.
        /// </summary>
        [Fact]
        public void Extract_NotRequiredMissing_NoFieldNoProblem()
        {
            TextDocument doc = Parse("Other: value");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", false, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves that null document throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Extract_NullDocument_Throws()
        {
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            Assert.Throws<ArgumentNullException>(() => FieldExtractor.Extract(null!, fields));
        }

        /// <summary>
        /// Proves that a null field definition in the list throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Extract_NullFieldDefinition_Throws()
        {
            TextDocument doc = Parse("Name: John");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                null!
            };

            Assert.Throws<ArgumentNullException>(() => FieldExtractor.Extract(doc, fields));
        }

        /// <summary>
        /// Proves that null fields list throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void Extract_NullFields_Throws()
        {
            TextDocument doc = Parse("Name: John");
            Assert.Throws<ArgumentNullException>(() => FieldExtractor.Extract(doc, null!));
        }

        /// <summary>
        /// Proves that a required missing field produces a missing-required problem.
        /// </summary>
        [Fact]
        public void Extract_RequiredMissing_ProducesProblem()
        {
            TextDocument doc = Parse("Other: value");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Empty(result.Fields);
            Assert.Single(result.Problems);
            Assert.Equal("missing-required", result.Problems[0].Code);
            Assert.Equal("name", result.Problems[0].FieldName);
            Assert.Empty(result.Problems[0].LineNumbers);
        }

        /// <summary>
        /// Proves that a matching label extracts the value after the colon.
        /// </summary>
        [Fact]
        public void Extract_SingleMatch_ReturnsField()
        {
            TextDocument doc = Parse("Name: John Doe");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Single(result.Fields);
            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("John Doe", result.Fields[0].Value);
            Assert.Equal("John Doe", result.Fields[0].RawText);
            Assert.Equal(1, result.Fields[0].LineNumber);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves that extraction works with multiple sections.
        /// </summary>
        [Fact]
        public void Extract_WithSections_Works()
        {
            TextDocument doc = Parse("Name: John\nAge: 30\n\nEmail: john@example.com");
            List<FieldDefinition> fields = new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("age", "Age", true, new DecimalConverter()),
                new FieldDefinition("email", "Email", true, new TextConverter())
            };

            ExtractionResult result = FieldExtractor.Extract(doc, fields);

            Assert.Equal(3, result.Fields.Count);
        }
        /// <summary>Builds the contact field definitions shared by the extraction tests.</summary>
        /// <returns>The field definitions.</returns>
        private static List<FieldDefinition> ContactFields()
        {
            return new List<FieldDefinition>
            {
                new FieldDefinition("name", "Name", true, new TextConverter()),
                new FieldDefinition("age", "Age", true, new DecimalConverter()),
                new FieldDefinition("email", "Email", false, new TextConverter())
            };
        }

        /// <summary>Parses test text into a document.</summary>
        /// <param name="text">The text to parse.</param>
        /// <returns>The parsed document.</returns>
        private static TextDocument Parse(string text) => TextDocument.Parse(text);
    }

    /// <summary>
    /// A converter that succeeds with null to test the InvalidOperationException path.
    /// </summary>
    internal sealed class NullConverter : IFieldConverter
    {
        /// <param name="text">The text, which is ignored.</param>
        /// <returns>A successful result holding null.</returns>
        public ConversionResult Convert(string text)
        {
            return ConversionResult.Success(null!);
        }
    }
}

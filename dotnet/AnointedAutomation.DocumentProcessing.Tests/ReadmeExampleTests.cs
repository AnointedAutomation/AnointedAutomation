// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DocumentProcessing.Tests
{
    /// <summary>
    /// Proves the README quick-start example compiles and runs with the expected output.
    /// </summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// Proves the exact README example works end-to-end.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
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

            Assert.Equal(4, result.Fields.Count);
            Assert.Empty(result.Problems);

            Assert.Equal("name", result.Fields[0].FieldName);
            Assert.Equal("John Doe", result.Fields[0].Value);
            Assert.Equal(1, result.Fields[0].LineNumber);

            Assert.Equal("age", result.Fields[1].FieldName);
            Assert.Equal(30m, result.Fields[1].Value);
            Assert.Equal(2, result.Fields[1].LineNumber);

            Assert.Equal("email", result.Fields[2].FieldName);
            Assert.Equal("john@example.com", result.Fields[2].Value);
            Assert.Equal(4, result.Fields[2].LineNumber);

            Assert.Equal("phone", result.Fields[3].FieldName);
            Assert.Equal("555-1234", result.Fields[3].Value);
            Assert.Equal(5, result.Fields[3].LineNumber);
        }
    }
}

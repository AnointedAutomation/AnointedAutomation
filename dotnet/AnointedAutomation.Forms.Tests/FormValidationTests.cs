// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using AnointedAutomation.Forms;
using Xunit;

namespace AnointedAutomation.Forms.Tests
{
    /// <summary>
    /// Tests for validating JSON submissions: required values, nested paths, bounds, choices, dates, unknown fields
    /// and numbers outside the decimal range, all returned as findings instead of exceptions.
    /// </summary>
    public class FormValidationTests
    {

        private const string AaDuplicateLiteral1 = "contact.name";
        private const string AaDuplicateLiteral2 = "contact.age";
        private const string AaDuplicateLiteral3 = "contact.color";
        private const string AaDuplicateLiteral4 = "contact";
        private const string AaDuplicateLiteral5 = "start";
        /// <summary>
        /// Proves the README quick-start example compiles and returns the documented failures.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            FormField name = FormField.Text(AaDuplicateLiteral1, required: true, minLength: 2, maxLength: 100);
            FormField age = FormField.Number(AaDuplicateLiteral2, required: false, min: 0, max: 150);
            FormField subscribed = FormField.Boolean("contact.subscribed", required: false);
            FormField date = FormField.Date("contact.born", required: false, min: new DateOnly(1900, 1, 1), max: DateOnly.FromDateTime(DateTime.UtcNow));
            FormField color = FormField.Choice(AaDuplicateLiteral3, required: false, new[] { "red", "green", "blue" });

            FormSchema schema = FormSchema.Create(AaDuplicateLiteral4, new[] { name, age, subscribed, date, color });

            JsonObject submission = new JsonObject
            {
                [AaDuplicateLiteral4] = new JsonObject
                {
                    ["name"] = "A",
                    ["age"] = 200,
                    ["color"] = "purple"
                }
            };

            FormValidationResult result = FormValidator.Validate(schema, submission);

            Assert.False(result.IsValid);
            Assert.Equal(new[] { AaDuplicateLiteral1, AaDuplicateLiteral2, AaDuplicateLiteral3 }, result.Errors.Select(error => error.FieldId));
            Assert.Equal(new[] { FormErrorCodes.TooShort, FormErrorCodes.AboveMax, FormErrorCodes.InvalidChoice }, result.Errors.Select(error => error.Code));
        }

        /// <summary>
        /// Proves a date that does not parse yields only the invalid-date error, and a parsed date uses its bounds.
        /// </summary>
        [Fact]
        public void Validate_DateParsingAndBounds_ReturnsExpectedErrors()
        {
            FormField start = FormField.Date(AaDuplicateLiteral5, required: false, min: new DateOnly(2020, 1, 1), max: new DateOnly(2020, 12, 31));
            FormSchema schema = FormSchema.Create("event", new[] { start });

            FormValidationResult invalid = FormValidator.Validate(schema, new JsonObject { [AaDuplicateLiteral5] = "2020/06/01" });
            FormValidationResult early = FormValidator.Validate(schema, new JsonObject { [AaDuplicateLiteral5] = "2019-12-31" });

            FieldError invalidError = Assert.Single(invalid.Errors);
            Assert.Equal(FormErrorCodes.InvalidDate, invalidError.Code);
            FieldError earlyError = Assert.Single(early.Errors);
            Assert.Equal(FormErrorCodes.BelowMin, earlyError.Code);
        }

        /// <summary>
        /// Proves nested paths resolve and that every simultaneous failure of a field is returned in schema order.
        /// </summary>
        [Fact]
        public void Validate_NestedPathsAndMultipleFailures_ReturnsEveryError()
        {
            FormField name = FormField.Text(AaDuplicateLiteral1, required: true, minLength: 2, maxLength: 10);
            FormField age = FormField.Number(AaDuplicateLiteral2, required: false, min: 0, max: 150);
            FormField color = FormField.Choice(AaDuplicateLiteral3, required: false, new[] { "red", "green", "blue" });
            FormSchema schema = FormSchema.Create(AaDuplicateLiteral4, new[] { name, age, color });
            JsonObject submission = new JsonObject
            {
                [AaDuplicateLiteral4] = new JsonObject
                {
                    ["name"] = "A",
                    ["age"] = 200,
                    ["color"] = "purple"
                }
            };

            FormValidationResult result = FormValidator.Validate(schema, submission);

            Assert.False(result.IsValid);
            Assert.Equal(3, result.Errors.Count);
            Assert.Equal(new[] { AaDuplicateLiteral1, AaDuplicateLiteral2, AaDuplicateLiteral3 }, result.Errors.Select(error => error.FieldId));
            Assert.Equal(new[] { FormErrorCodes.TooShort, FormErrorCodes.AboveMax, FormErrorCodes.InvalidChoice }, result.Errors.Select(error => error.Code));
        }

        /// <summary>
        /// Proves a number outside the decimal range returns a type finding instead of throwing.
        /// </summary>
        [Fact]
        public void Validate_NumberOutsideDecimalRange_ReturnsTypeError()
        {
            FormField amount = FormField.Number("amount", required: true, min: 0, max: 100);
            FormSchema schema = FormSchema.Create("payment", new[] { amount });
            JsonObject? submission = JsonNode.Parse("{\"amount\":1e400}") as JsonObject;

            Assert.NotNull(submission);
            FormValidationResult result = FormValidator.Validate(schema, submission);

            Assert.False(result.IsValid);
            FieldError error = Assert.Single(result.Errors);
            Assert.Equal("amount", error.FieldId);
            Assert.Equal(FormErrorCodes.Type, error.Code);
        }

        /// <summary>
        /// Proves a required missing field is reported while false and zero count as supplied values.
        /// </summary>
        [Fact]
        public void Validate_RequiredMissingAndSuppliedZeroAndFalse_ReportsOnlyRequired()
        {
            FormField name = FormField.Text("name", required: true, minLength: null, maxLength: null);
            FormField count = FormField.Number("count", required: true, min: 0, max: 10);
            FormField accepted = FormField.Boolean("accepted", required: true);
            FormSchema schema = FormSchema.Create("flags", new[] { name, count, accepted });
            JsonObject submission = new JsonObject
            {
                ["count"] = 0,
                ["accepted"] = false
            };

            FormValidationResult result = FormValidator.Validate(schema, submission);

            Assert.False(result.IsValid);
            FieldError error = Assert.Single(result.Errors);
            Assert.Equal("name", error.FieldId);
            Assert.Equal(FormErrorCodes.Required, error.Code);
        }

        /// <summary>
        /// Proves unknown leaf paths are reported after schema field errors without flagging a known parent object.
        /// </summary>
        [Fact]
        public void Validate_UnknownFields_ReportsUnknownLeafPathsInDocumentOrder()
        {
            FormField city = FormField.Text("address.city", required: true, minLength: null, maxLength: null);
            FormSchema schema = FormSchema.Create("address-form", new[] { city });
            JsonObject submission = new JsonObject
            {
                ["address"] = new JsonObject
                {
                    ["city"] = "Nashville",
                    ["zip"] = "37201"
                },
                ["extra"] = true
            };

            FormValidationResult result = FormValidator.Validate(schema, submission);

            Assert.False(result.IsValid);
            Assert.Equal(new[] { "address.zip", "extra" }, result.Errors.Select(error => error.FieldId));
            Assert.All(result.Errors, error => Assert.Equal(FormErrorCodes.UnknownField, error.Code));
        }

        /// <summary>
        /// Proves a wrong JSON type yields only the type error for that field.
        /// </summary>
        [Fact]
        public void Validate_WrongType_ReturnsOnlyTypeError()
        {
            FormField age = FormField.Number("age", required: false, min: 0, max: 150);
            FormSchema schema = FormSchema.Create("person", new[] { age });
            JsonObject submission = new JsonObject
            {
                ["age"] = "old"
            };

            FormValidationResult result = FormValidator.Validate(schema, submission);

            FieldError error = Assert.Single(result.Errors);
            Assert.Equal("age", error.FieldId);
            Assert.Equal(FormErrorCodes.Type, error.Code);
        }
    }
}

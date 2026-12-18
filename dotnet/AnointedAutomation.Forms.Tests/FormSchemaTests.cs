// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Forms;
using Xunit;

namespace AnointedAutomation.Forms.Tests
{
    /// <summary>
    /// Tests for schema creation: valid definitions are accepted and invalid ones throw
    /// FormSchemaException with every problem.
    /// </summary>
    public class FormSchemaTests
    {
        /// <summary>
        /// A blank id is rejected.
        /// </summary>
        [Fact]
        public void Create_BlankId_Throws()
        {
            FormField field = FormField.Text("   ", required: true, minLength: null, maxLength: null);

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { field }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("blank id"));
        }

        /// <summary>
        /// Duplicate choices within one choice field are rejected.
        /// </summary>
        [Fact]
        public void Create_DuplicateChoices_Throws()
        {
            FormField field = FormField.Choice("color", required: false, new[] { "red", "red", "blue" });

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { field }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("duplicate choice"));
        }

        /// <summary>
        /// Duplicate field ids are rejected with a problem for each duplicate.
        /// </summary>
        [Fact]
        public void Create_DuplicateIds_Throws()
        {
            FormField first = FormField.Text("email", required: true, minLength: null, maxLength: null);
            FormField second = FormField.Text("email", required: false, minLength: null, maxLength: null);

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { first, second }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("Duplicate"));
        }

        /// <summary>
        /// An empty choice list is rejected.
        /// </summary>
        [Fact]
        public void Create_EmptyChoices_Throws()
        {
            FormField field = FormField.Choice("color", required: false, Array.Empty<string>());

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { field }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("empty choice list"));
        }

        /// <summary>
        /// A text field with minLength above maxLength is rejected.
        /// </summary>
        [Fact]
        public void Create_MinAboveMax_Throws()
        {
            FormField field = FormField.Text("name", required: true, minLength: 10, maxLength: 5);

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { field }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("minLength above maxLength"));
        }

        /// <summary>
        /// A negative text length is rejected.
        /// </summary>
        [Fact]
        public void Create_NegativeLength_Throws()
        {
            FormField field = FormField.Text("name", required: true, minLength: -1, maxLength: null);

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { field }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("negative minLength"));
        }

        /// <summary>
        /// An id that is a parent path of another field id is rejected.
        /// </summary>
        [Fact]
        public void Create_ParentAndChildIds_Throws()
        {
            FormField parent = FormField.Text("address", required: false, minLength: null, maxLength: null);
            FormField child = FormField.Text("address.city", required: false, minLength: null, maxLength: null);

            FormSchemaException ex = Assert.Throws<FormSchemaException>(() => FormSchema.Create("form", new[] { parent, child }));

            Assert.Single(ex.Problems);
            Assert.Contains(ex.Problems, p => p.Contains("parent path"));
        }

        /// <summary>
        /// A well-formed schema is accepted and exposes its id and fields in order.
        /// </summary>
        [Fact]
        public void Create_ValidSchema_ReturnsSchema()
        {
            FormField name = FormField.Text("name", required: true, minLength: 1, maxLength: 50);
            FormField age = FormField.Number("age", required: false, min: 0, max: 150);

            FormSchema schema = FormSchema.Create("registration", new[] { name, age });

            Assert.Equal("registration", schema.FormId);
            Assert.Equal(2, schema.Fields.Count);
            Assert.Same(name, schema.Fields[0]);
            Assert.Same(age, schema.Fields[1]);
        }
    }
}

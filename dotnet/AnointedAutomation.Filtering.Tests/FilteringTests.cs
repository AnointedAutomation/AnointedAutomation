// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Filtering;
using Xunit;

namespace AnointedAutomation.Filtering.Tests
{
    public class Sample
    {
        public bool Active { get; set; }
        public int Age { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class FilteringTests
    {
        private static FieldRegistry<Sample> BuildRegistry()
        {
            FieldRegistry<Sample> registry = new FieldRegistry<Sample>();
            registry.Register("Name", (Sample s) => s.Name);
            registry.Register("Age", (Sample s) => s.Age);
            registry.Register("Active", (Sample s) => s.Active);
            return registry;
        }

        [Fact]
        public void Registry_Register_And_TryGetField()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            bool found = registry.TryGetField("Name", out RegisteredField? field);
            Assert.True(found);
            Assert.NotNull(field);
            Assert.Equal("Name", field.Name);
        }

        [Fact]
        public void Registry_Duplicate_Throws()
        {
            FieldRegistry<Sample> registry = new FieldRegistry<Sample>();
            registry.Register("Name", (Sample s) => s.Name);
            Assert.Throws<ArgumentException>(() => registry.Register("Name", (Sample s) => s.Name));
        }

        [Fact]
        public void Registry_Unknown_Type_Throws()
        {
            FieldRegistry<Sample> registry = new FieldRegistry<Sample>();
            Assert.Throws<ArgumentException>(() => registry.Register("Bad", (Sample s) => s));
        }

        [Fact]
        public void Validate_ValidTree_NoErrors()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Name", FilterOperator.Equal, new List<string> { "Alice" }, false);
            IReadOnlyList<FilterError> errors = compiler.Validate(condition);
            Assert.Empty(errors);
        }

        [Fact]
        public void Validate_UnknownField_Error()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Nope", FilterOperator.Equal, new List<string> { "x" }, false);
            IReadOnlyList<FilterError> errors = compiler.Validate(condition);
            Assert.Single(errors);
            Assert.Equal(FilterErrorKind.UnknownField, errors[0].Kind);
        }

        [Fact]
        public void Validate_EmptyGroup_Error()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterGroup group = new FilterGroup(LogicalOperator.And, new List<FilterNode>());
            IReadOnlyList<FilterError> errors = compiler.Validate(group);
            Assert.Single(errors);
            Assert.Equal(FilterErrorKind.EmptyGroup, errors[0].Kind);
        }

        [Fact]
        public void Compile_And_Execute_Equal()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Name", FilterOperator.Equal, new List<string> { "Alice" }, false);
            CompiledFilter<Sample> compiled = compiler.Compile(condition);
            Sample s1 = new Sample { Name = "Alice", Age = 30 };
            Sample s2 = new Sample { Name = "Bob", Age = 25 };
            Assert.True(compiled.Predicate(s1));
            Assert.False(compiled.Predicate(s2));
        }

        [Fact]
        public void Compile_And_Execute_Between()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Age", FilterOperator.Between, new List<string> { "20", "30" }, false);
            CompiledFilter<Sample> compiled = compiler.Compile(condition);
            Sample s1 = new Sample { Name = "Alice", Age = 25 };
            Sample s2 = new Sample { Name = "Bob", Age = 40 };
            Assert.True(compiled.Predicate(s1));
            Assert.False(compiled.Predicate(s2));
        }

        [Fact]
        public void Compile_And_Execute_In()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Name", FilterOperator.In, new List<string> { "Alice", "Bob" }, false);
            CompiledFilter<Sample> compiled = compiler.Compile(condition);
            Sample s1 = new Sample { Name = "Bob" };
            Sample s2 = new Sample { Name = "Charlie" };
            Assert.True(compiled.Predicate(s1));
            Assert.False(compiled.Predicate(s2));
        }

        [Fact]
        public void Compile_And_Execute_Group_And()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            List<FilterNode> children = new List<FilterNode>();
            children.Add(new FilterCondition("Name", FilterOperator.Equal, new List<string> { "Alice" }, false));
            children.Add(new FilterCondition("Age", FilterOperator.GreaterThan, new List<string> { "20" }, false));
            FilterGroup group = new FilterGroup(LogicalOperator.And, children);
            CompiledFilter<Sample> compiled = compiler.Compile(group);
            Sample s1 = new Sample { Name = "Alice", Age = 30 };
            Sample s2 = new Sample { Name = "Alice", Age = 10 };
            Assert.True(compiled.Predicate(s1));
            Assert.False(compiled.Predicate(s2));
        }

        [Fact]
        public void Compile_Invalid_Throws()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Nope", FilterOperator.Equal, new List<string> { "x" }, false);
            Assert.Throws<FilterValidationException>(() => compiler.Compile(condition));
        }

        [Fact]
        public void IsNull_Works()
        {
            FieldRegistry<Sample> registry = BuildRegistry();
            registry.Register("NameNull", (Sample s) => s.Name);
            // use Name field with IsNull not supported for non-nullable string? Actually string is nullable reference; IsNull supported.
            FilterCompiler<Sample> compiler = new FilterCompiler<Sample>(registry);
            FilterCondition condition = new FilterCondition("Name", FilterOperator.IsNull, new List<string>(), false);
            CompiledFilter<Sample> compiled = compiler.Compile(condition);
            Sample s1 = new Sample { Name = null! };
            Sample s2 = new Sample { Name = "Alice" };
            Assert.True(compiled.Predicate(s1));
            Assert.False(compiled.Predicate(s2));
        }
    }
}
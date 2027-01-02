// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Enums;
using Xunit;

namespace AnointedAutomation.Filtering.Tests
{
    /// <summary>
    /// Unit tests for SortApplier: multi-key ordering is stable on ties, rejects empty keys, duplicates and unknown fields.
    /// </summary>
    public sealed class SortApplierTests
    {
        /// <summary>
        /// Proves that sorting by age descending then name ascending orders records correctly.
        /// Assumption: a composite key order sorts by the first key, then the second key within ties.
        /// Grounded in: SQL ORDER BY semantics and LINQ ThenBy chaining.
        /// </summary>
        [Fact]
        public void Apply_AgeDescThenNameAsc_Ordered()
        {
            FieldRegistry<Person> registry = NewRegistry();
            SortApplier<Person> applier = new SortApplier<Person>(registry);

            List<Person> people = new()
            {
                new Person { Id = 1, Name = "Alice", Age = 30 },
                new Person { Id = 2, Name = "Bob", Age = 25 },
                new Person { Id = 3, Name = "Charlie", Age = 30 },
                new Person { Id = 4, Name = "Diana", Age = 25 }
            };

            IOrderedQueryable<Person> ordered = applier.Apply(
                people.AsQueryable(),
                new List<SortKey>
                {
                    new SortKey("age", SortDirection.Descending),
                    new SortKey("name", SortDirection.Ascending)
                });

            List<Person> result = ordered.ToList();
            Assert.Equal(4, result.Count);
            Assert.Equal("Alice", result[0].Name);
            Assert.Equal(30, result[0].Age);
            Assert.Equal("Charlie", result[1].Name);
            Assert.Equal(30, result[1].Age);
            Assert.Equal("Bob", result[2].Name);
            Assert.Equal(25, result[2].Age);
            Assert.Equal("Diana", result[3].Name);
            Assert.Equal(25, result[3].Age);
        }

        /// <summary>
        /// Proves that an empty key list throws immediately.
        /// Assumption: Apply rejects empty input with ArgumentException naming the parameter.
        /// Grounded in: the fail-fast rule that invalid input throws at once.
        /// </summary>
        [Fact]
        public void Apply_NoKeys_Throws()
        {
            FieldRegistry<Person> registry = NewRegistry();
            SortApplier<Person> applier = new SortApplier<Person>(registry);

            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                applier.Apply(Enumerable.Empty<Person>().AsQueryable(), new List<SortKey>()));
            Assert.Equal("keys", ex.ParamName);
        }

        /// <summary>
        /// Proves that ties on every sort key keep source order (stable sort).
        /// Assumption: LINQ to Objects OrderBy/ThenBy are stable sorts.
        /// Grounded in: .NET documentation that OrderBy/ThenBy perform stable sorting.
        /// </summary>
        [Fact]
        public void Apply_Ties_KeepSourceOrder()
        {
            FieldRegistry<Person> registry = NewRegistry();
            SortApplier<Person> applier = new SortApplier<Person>(registry);

            List<Person> people = new()
            {
                new Person { Id = 1, Name = "Alice", Age = 30 },
                new Person { Id = 2, Name = "Bob", Age = 30 },
                new Person { Id = 3, Name = "Charlie", Age = 30 }
            };

            IOrderedQueryable<Person> ordered = applier.Apply(
                people.AsQueryable(),
                new List<SortKey>
                {
                    new SortKey("age", SortDirection.Ascending)
                });

            List<Person> result = ordered.ToList();
            Assert.Equal(3, result.Count);
            Assert.Equal("Alice", result[0].Name);
            Assert.Equal("Bob", result[1].Name);
            Assert.Equal("Charlie", result[2].Name);
        }

        /// <summary>
        /// Proves that an unknown field throws FilterValidationException with UnknownField kind.
        /// Assumption: Apply rejects unregistered fields at once instead of sorting silently.
        /// Grounded in: server authority over what callers may sort on.
        /// </summary>
        [Fact]
        public void Apply_UnknownField_Throws()
        {
            FieldRegistry<Person> registry = NewRegistry();
            SortApplier<Person> applier = new SortApplier<Person>(registry);

            FilterValidationException ex = Assert.Throws<FilterValidationException>(() =>
                applier.Apply(
                    Enumerable.Empty<Person>().AsQueryable(),
                    new List<SortKey> { new SortKey("salary", SortDirection.Ascending) }));

            Assert.Single(ex.Errors);
            Assert.Equal("root", ex.Errors[0].Path);
            Assert.Equal("salary", ex.Errors[0].Field);
            Assert.Equal("UnknownField", ex.Errors[0].Kind);
        }

        private static FieldRegistry<Person> NewRegistry()
        {
            FieldRegistry<Person> registry = new FieldRegistry<Person>();
            registry.Register("id", person => person.Id);
            registry.Register("name", person => person.Name);
            registry.Register("age", person => person.Age);
            return registry;
        }

        private sealed class Person
        {
            public int Age { get; set; }
            public int Id { get; set; }
            public string Name { get; set; } = null!;
        }
    }
}

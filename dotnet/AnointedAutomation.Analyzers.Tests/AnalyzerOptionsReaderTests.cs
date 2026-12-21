// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the typed option reads, the list split, the AA9000 error for a malformed value and the test-project
    /// detection that every rule relies on.
    /// </summary>
    public class AnalyzerOptionsReaderTests
    {
        private const string IsTestProjectKey = "build_property.IsTestProject";

        private const string Key = "anointed_automation.sample";

        /// <summary>
        /// Proves a configured boolean is read as a bool rather than compared as text.
        /// </summary>
        [Fact]
        public void GetBool_ReadsTheConfiguredValue()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader(" TRUE ");

            Assert.True(reader.GetBool(tree, Key, defaultValue: false));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves a malformed boolean is not ignored: the rule keeps its default and AA9000 names the key and value.
        /// </summary>
        [Fact]
        public void GetBool_ReportsInvalidOptionAndFallsBackToTheDefault()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("sometimes");

            Assert.True(reader.GetBool(tree, Key, defaultValue: true));

            Diagnostic diagnostic = Assert.Single(reader.Diagnostics);
            Assert.Equal(DiagnosticIds.InvalidOption, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Null(diagnostic.Location.SourceTree);
            Assert.Equal("Invalid analyzer option " + Key + ": sometimes", diagnostic.GetMessage());
        }

        /// <summary>
        /// Proves the reader has no default of its own: without the key it returns the default the rule declares.
        /// </summary>
        [Fact]
        public void GetBool_ReturnsTheCallerDefaultWhenTheKeyIsUnset()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader(null);

            Assert.True(reader.GetBool(tree, Key, defaultValue: true));
            Assert.False(reader.GetBool(tree, Key, defaultValue: false));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves an enum option is read by member name, ignoring case.
        /// </summary>
        [Fact]
        public void GetEnum_ReadsTheConfiguredMemberName()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("always");

            Assert.Equal(SampleMode.Always, reader.GetEnum(tree, Key, SampleMode.Auto));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves a number is not accepted as an enum member, so a value cannot silently select a member by position.
        /// </summary>
        [Fact]
        public void GetEnum_RejectsANumber()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("1");

            Assert.Equal(SampleMode.Auto, reader.GetEnum(tree, Key, SampleMode.Auto));
            Assert.Single(reader.Diagnostics);
        }

        /// <summary>
        /// Proves an enum option that names no member reports AA9000 and keeps the declared default.
        /// </summary>
        [Fact]
        public void GetEnum_ReportsInvalidOptionAndFallsBackToTheDefault()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("Loud");

            Assert.Equal(SampleMode.Never, reader.GetEnum(tree, Key, SampleMode.Never));

            Diagnostic diagnostic = Assert.Single(reader.Diagnostics);
            Assert.Equal(DiagnosticIds.InvalidOption, diagnostic.Id);
            Assert.Equal("Invalid analyzer option " + Key + ": Loud", diagnostic.GetMessage());
        }

        /// <summary>
        /// Proves a value that is not a whole number is not parsed as one: the rule keeps its default and AA9000 names
        /// the key and the value.
        /// </summary>
        [Fact]
        public void GetInt_NotNumber_ReportsAA9000AndDefault()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("many");

            Assert.Equal(2, reader.GetInt(tree, Key, defaultValue: 2, range: (0, 5)));

            Diagnostic diagnostic = Assert.Single(reader.Diagnostics);
            Assert.Equal(DiagnosticIds.InvalidOption, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Equal("Invalid analyzer option " + Key + ": many", diagnostic.GetMessage());
        }

        /// <summary>
        /// Proves a number outside the declared range is not clamped: the rule keeps its default and AA9000 names the
        /// key and the value, so a typo cannot silently widen the limit.
        /// </summary>
        [Fact]
        public void GetInt_OutOfRange_ReportsAA9000AndDefault()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("9");

            Assert.Equal(2, reader.GetInt(tree, Key, defaultValue: 2, range: (0, 5)));

            Diagnostic diagnostic = Assert.Single(reader.Diagnostics);
            Assert.Equal(DiagnosticIds.InvalidOption, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Equal("Invalid analyzer option " + Key + ": 9", diagnostic.GetMessage());
        }

        /// <summary>
        /// Proves a whole number inside its range is read as an int, so a depth or a count is not compared as text.
        /// </summary>
        [Fact]
        public void GetInt_Valid_ReturnsValue()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader(" 3 ");

            Assert.Equal(3, reader.GetInt(tree, Key, defaultValue: 2, range: (0, 5)));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves an unset list is empty rather than a single empty entry.
        /// </summary>
        [Fact]
        public void GetStringList_IsEmptyWhenTheKeyIsUnset()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader(null);

            Assert.Empty(reader.GetStringList(tree, Key));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves a list also splits on a comma, the separator that survives in .editorconfig (a semicolon starts a
        /// comment there, so only the first entry would reach the analyzer).
        /// </summary>
        [Fact]
        public void GetStringList_SplitsOnCommaToo()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("first, second; third");

            Assert.Equal(new[] { "first", "second", "third" }, reader.GetStringList(tree, Key));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves the list option splits on <c>;</c>, trims each entry and drops empty entries.
        /// </summary>
        [Fact]
        public void GetStringList_SplitsOnSemicolonAndTrimsEntries()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("first; second ;;third ");

            Assert.Equal(new[] { "first", "second", "third" }, reader.GetStringList(tree, Key));
            Assert.Empty(reader.Diagnostics);
        }

        /// <summary>
        /// Proves one bad key reports one error even when several trees read it, so a build is not flooded.
        /// </summary>
        [Fact]
        public void InvalidOption_IsReportedOncePerKey()
        {
            (AnalyzerOptionsReader reader, SyntaxTree tree) = CreateReader("sometimes");

            reader.GetBool(tree, Key, defaultValue: false);
            reader.GetBool(tree, Key, defaultValue: false);

            Assert.Single(reader.Diagnostics);
        }

        /// <summary>
        /// Proves the MSBuild property the package's props file exposes wins over a non-test assembly name.
        /// </summary>
        [Fact]
        public void IsTestProject_IsTrueWhenBuildPropertyIsTestProjectIsTrue()
        {
            AnalyzerOptions options = CreateOptions(
                treeValues: null,
                globalValues: new Dictionary<string, string> { [IsTestProjectKey] = "true" });

            Assert.True(AnalyzerOptionsReader.IsTestProject(options, CSharpCompilation.Create("Company.Specs")));
        }

        /// <summary>
        /// Proves a test assembly is recognized by its name suffix, in both spellings, and a normal assembly is not.
        /// </summary>
        /// <param name="assemblyName">The assembly name to check.</param>
        /// <param name="expected">Whether the name marks a test project.</param>
        [Theory]
        [InlineData("Company.Product.Tests", true)]
        [InlineData("Company.Product.Test", true)]
        [InlineData("Company.Product", false)]
        public void IsTestProject_ReadsTheAssemblyNameSuffix(string assemblyName, bool expected)
        {
            Assert.Equal(expected, AnalyzerOptionsReader.IsTestProject(CreateOptions(null), CSharpCompilation.Create(assemblyName)));
        }

        private static AnalyzerOptions CreateOptions(Dictionary<string, string>? treeValues)
        {
            return CreateOptions(treeValues, globalValues: null);
        }

        private static AnalyzerOptions CreateOptions(Dictionary<string, string>? treeValues, Dictionary<string, string>? globalValues)
        {
            return new AnalyzerOptions(
                ImmutableArray<AdditionalText>.Empty,
                new TestOptionsProvider(treeValues, globalValues));
        }

        private static (AnalyzerOptionsReader Reader, SyntaxTree Tree) CreateReader(string? configuredValue)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText("class C { }", path: "C.cs");
            Dictionary<string, string> values = new Dictionary<string, string>();
            if (configuredValue != null)
            {
                values[Key] = configuredValue;
            }

            return (new AnalyzerOptionsReader(CreateOptions(values)), tree);
        }

        private enum SampleMode
        {
            Auto,
            Always,
            Never
        }

        private sealed class TestOptions : AnalyzerConfigOptions
        {
            internal static readonly TestOptions Empty = new TestOptions(null);

            private readonly Dictionary<string, string>? values;

            internal TestOptions(Dictionary<string, string>? values)
            {
                this.values = values;
            }

            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            {
                if (values != null && values.TryGetValue(key, out string? configured))
                {
                    value = configured;
                    return true;
                }

                value = null;
                return false;
            }
        }

        private sealed class TestOptionsProvider : AnalyzerConfigOptionsProvider
        {
            private readonly TestOptions globalOptions;
            private readonly TestOptions treeOptions;

            internal TestOptionsProvider(Dictionary<string, string>? treeValues, Dictionary<string, string>? globalValues)
            {
                treeOptions = new TestOptions(treeValues);
                globalOptions = new TestOptions(globalValues);
            }

            public override AnalyzerConfigOptions GlobalOptions => globalOptions;

            public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => treeOptions;

            public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => TestOptions.Empty;
        }
    }
}

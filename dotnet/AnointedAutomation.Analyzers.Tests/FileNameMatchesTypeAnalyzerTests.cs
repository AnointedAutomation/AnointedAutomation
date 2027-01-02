// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Meziantou.Analyzer MA0048 tests, Copyright (c) Meziantou, licensed under MIT. Modified by Anointed Automation.

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class FileNameMatchesTypeAnalyzerTests
    {
        [Fact]
        public async Task Reports_TypeInMismatchedFile()
        {
            string source = @"class {|AA0032:C|}
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FileNameMatchesTypeAnalyzer>(source);
        }

        [Fact]
        public async Task FullMessage_IsAsserted()
        {
            string source = "class C { }";

            await AnalyzerTest.VerifyAnalyzerWithMessageAsync<FileNameMatchesTypeAnalyzer>(
                "AA0032",
                source,
                "C",
                "The file name must match the type name 'C'");
        }

        [Fact]
        public async Task StaysQuiet_WhenFileNameMatches()
        {
            string source = @"namespace MyProject;

class MyProject
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("MyProject.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenFileNameMatchesIgnoringCase()
        {
            string source = @"class Foo
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("foo.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenGenericArityFileName()
        {
            string source = @"class Foo<T>
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Foo`1.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenGenericTypeNameInBraces()
        {
            string source = @"class Foo<T>
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Foo{T}.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenGenericTypeNameOfT()
        {
            string source = @"class Foo<T>
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("FooOfT.cs", source);
        }

        [Fact]
        public async Task Reports_WhenGenericFileNameDoesNotMatch()
        {
            string source = @"class {|AA0032:Foo|}<T>
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Other.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenTypeIsFileLocal()
        {
            string source = @"file class Helper
{
    public void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Foo.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenTypeIsNested()
        {
            string source = @"class Outer
{
    class Nested
    {
        public void M() { }
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Outer.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_ForEnumMatchingFileName()
        {
            string source = @"enum Color
{
    Red
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Color.cs", source);
        }

        [Fact]
        public async Task Reports_EnumInMismatchedFile()
        {
            string source = @"enum {|AA0032:Size|}
{
    Red
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("Color.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_ForDelegateMatchingFileName()
        {
            string source = @"delegate void D();";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("D.cs", source);
        }

        [Fact]
        public async Task Reports_DelegateInMismatchedFile()
        {
            string source = @"delegate {|AA0032:Other|} void();";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("D.cs", source);
        }

        [Fact]
        public async Task StaysQuiet_WhenGeneratedCode()
        {
            string source = @"class C
{
    void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FileNameMatchesTypeAnalyzer>("X.g.cs", source);
        }
    }
}
